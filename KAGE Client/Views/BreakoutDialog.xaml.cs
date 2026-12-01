using KAGE_Client.Services;
using System.Windows;
using System.Windows.Controls;
using Wpf.Ui.Controls;

namespace KAGE_Client.Views;

public partial class BreakoutDialog : FluentWindow {
    private readonly string? _passwordHash;
    private readonly bool _noticeOnly;

    private BreakoutDialog(string heading, string message, string? passwordHash, bool noticeOnly) {
        _passwordHash = passwordHash;
        _noticeOnly = noticeOnly;

        InitializeComponent();

        HeadingText.Text = heading;
        MessageText.Text = message;

        if (_noticeOnly) {
            PasswordSection.Visibility = Visibility.Collapsed;
            CancelButton.Visibility = Visibility.Collapsed;
            Grid.SetColumn(ConfirmButton, 0);
            Grid.SetColumnSpan(ConfirmButton, 3);
            ConfirmButton.Content = "OK";
            Loaded += (_, _) => ConfirmButton.Focus();
        } else {
            Loaded += (_, _) => PasswordInput.Focus();
        }
    }

    public static bool PromptPassword(Window owner, string passwordHash) {
        var dialog = new BreakoutDialog(
            "Clear saved configuration",
            "Enter the force provisioning password to clear this Client’s saved configuration.",
            passwordHash,
            noticeOnly: false
        ) {
            Owner = owner
        };
        return dialog.ShowDialog() == true;
    }

    public static void ShowNotice(Window owner, string heading, string message) {
        var dialog = new BreakoutDialog(heading, message, null, noticeOnly: true) {
            Owner = owner
        };
        dialog.ShowDialog();
    }

    private void ConfirmButton_Click(object sender, RoutedEventArgs e) {
        if (_noticeOnly) {
            DialogResult = true;
            return;
        }

        if (ProvisioningPassword.Matches(PasswordInput.Password, _passwordHash)) {
            DialogResult = true;
            return;
        }

        ErrorText.Text = "Incorrect force provisioning password. Try again.";
        ErrorText.Visibility = Visibility.Visible;
        PasswordInput.Clear();
        PasswordInput.Focus();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) {
        DialogResult = false;
    }
}
