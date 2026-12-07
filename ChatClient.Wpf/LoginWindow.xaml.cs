using System.Windows;
using System.Windows.Media;
using ChatShared;

namespace ChatClientWpf;

public partial class LoginWindow : Window
{
    private ChatConnection? _conn;
    private string _pendingUser = "";
    private bool _isRegisterMode;

    public LoginWindow()
    {
        InitializeComponent();
        SetRegisterMode(false);
    }

    /// <summary>Hiện thông báo ở cuối cửa sổ.</summary>
    public void ShowMessage(string text) => SetStatus(text, isError: true);

    private void SetStatus(string text, bool isError = false)
    {
        StatusText.Text = text;
        StatusText.Foreground = isError ? Palette.Danger : Palette.Muted;
    }

    private void SetBusy(bool busy)
    {
        LoginButton.IsEnabled = !busy;
        RegisterButton.IsEnabled = !busy;
        HostBox.IsEnabled = !busy;
        PortBox.IsEnabled = !busy;
        UserBox.IsEnabled = !busy;
        PassBox.IsEnabled = !busy;
        ConfirmPassBox.IsEnabled = !busy && _isRegisterMode;
    }

    /// <summary>Chuyển đổi giữa màn hình đăng nhập và đăng ký.</summary>
    private void SetRegisterMode(bool registerMode)
    {
        _isRegisterMode = registerMode;
        ConfirmPasswordPanel.Visibility = registerMode ? Visibility.Visible : Visibility.Collapsed;

        if (registerMode)
        {
            Title = "Chat Room - Đăng ký";
            FormTitle.Text = "Tạo tài khoản mới";
            FormSubtitle.Text = "Điền thông tin bên dưới để tham gia phòng chat.";
            LoginButton.Content = "Đăng ký ngay";
            RegisterButton.Content = "Quay lại đăng nhập";
            LoginButton.IsDefault = true;
            SetStatus("Vui lòng nhập tên đăng nhập và mật khẩu để tạo tài khoản.");
        }
        else
        {
            Title = "Chat Room - Đăng nhập";
            FormTitle.Text = "Chào mừng bạn!";
            FormSubtitle.Text = "Đăng nhập hoặc tạo tài khoản để tham gia phòng chat.";
            LoginButton.Content = "Đăng nhập";
            RegisterButton.Content = "Tạo tài khoản";
            LoginButton.IsDefault = true;
            ConfirmPassBox.Clear();
        }

        ConfirmPassBox.IsEnabled = registerMode;
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e)
        => _ = SubmitAsync(_isRegisterMode ? Cmd.Register : Cmd.Login);

    private void RegisterButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isRegisterMode)
        {
            SetRegisterMode(false);
            SetStatus("Bạn có thể đăng nhập bằng tài khoản của mình.");
        }
        else
        {
            SetRegisterMode(true);
            UserBox.Focus();
        }
    }

    private async Task SubmitAsync(string command)
    {
        var user = UserBox.Text.Trim();
        var password = PassBox.Password;

        if (user.Length == 0 || password.Length == 0)
        {
            SetStatus("Hãy nhập tên đăng nhập và mật khẩu.", isError: true);
            return;
        }

        if (command == Cmd.Register)
        {
            if (password.Length < 4)
            {
                SetStatus("Mật khẩu phải có ít nhất 4 ký tự.", isError: true);
                PassBox.Focus();
                return;
            }

            if (password != ConfirmPassBox.Password)
            {
                SetStatus("Mật khẩu xác nhận không khớp. Vui lòng nhập lại.", isError: true);
                ConfirmPassBox.Clear();
                ConfirmPassBox.Focus();
                return;
            }
        }

        SetBusy(true);
        if (!await EnsureConnectedAsync())
        {
            SetBusy(false);
            return;
        }

        _pendingUser = user;
        try
        {
            // Server hiện tại nhận lệnh REGISTER với tên đăng nhập và mật khẩu.
            // Mật khẩu xác nhận chỉ được kiểm tra ở Client, không gửi lên Server.
            await _conn!.SendAsync(command, user, password);
        }
        catch (Exception ex)
        {
            SetStatus($"Gửi yêu cầu thất bại: {ex.Message}", isError: true);
            SetBusy(false);
        }
    }

    /// <summary>Kết nối tới server nếu chưa có kết nối.</summary>
    private async Task<bool> EnsureConnectedAsync()
    {
        if (_conn != null) return true;

        if (!int.TryParse(PortBox.Text.Trim(), out var port) || port is < 1 or > 65535)
        {
            SetStatus("Cổng không hợp lệ.", isError: true);
            return false;
        }

        var conn = new ChatConnection();
        conn.MessageReceived += OnMessage;
        conn.Disconnected += OnDisconnected;

        try
        {
            SetStatus("Đang kết nối tới máy chủ...");
            await conn.ConnectAsync(HostBox.Text.Trim(), port);
        }
        catch (Exception ex)
        {
            conn.Dispose();
            SetStatus($"Không kết nối được: {ex.Message}", isError: true);
            return false;
        }

        _conn = conn;
        return true;
    }

    // Các callback của ChatConnection chạy trên luồng nền nên cập nhật UI qua Dispatcher.
    private void OnMessage(string cmd, string[] args)
    {
        Dispatcher.Invoke(() =>
        {
            if (cmd == Cmd.Ok && args.Length >= 1)
            {
                if (args[0] == Cmd.Login)
                {
                    var role = args.Length >= 2 && RoleExtensions.TryParseRole(args[1], out var r)
                        ? r : Role.User;
                    OpenMainWindow(role);
                }
                else if (args[0] == Cmd.Register)
                {
                    SetBusy(false);
                    SetRegisterMode(false);
                    PassBox.Clear();
                    ConfirmPassBox.Clear();
                    SetStatus("Đăng ký thành công! Hãy đăng nhập bằng tài khoản vừa tạo.");
                    UserBox.Focus();
                }
            }
            else if (cmd == Cmd.Err && args.Length >= 2)
            {
                SetStatus(args[1], isError: true);
                SetBusy(false);
            }
        });
    }

    private void OnDisconnected(string reason)
    {
        Dispatcher.Invoke(() =>
        {
            _conn = null;
            SetStatus($"Mất kết nối: {reason}", isError: true);
            SetBusy(false);
        });
    }

    private void OpenMainWindow(Role role)
    {
        // Chuyển kết nối sang MainWindow để không mất các gói ROOMS/USERS gửi ngay sau OK|LOGIN.
        var conn = _conn!;
        conn.MessageReceived -= OnMessage;
        conn.Disconnected -= OnDisconnected;
        _conn = null;

        var main = new MainWindow(conn, _pendingUser, role);
        Application.Current.MainWindow = main;
        main.Show();
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        _conn?.Dispose();
        base.OnClosed(e);
    }
}
