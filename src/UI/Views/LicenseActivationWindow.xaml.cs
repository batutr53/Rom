using System.Windows;
using MacroApp.Licensing.Client.ApiClient;
using BabeMacro.UI.Services;

namespace BabeMacro.UI.Views;

public partial class LicenseActivationWindow : Window
{
    private readonly ILicensingWorkflowService _workflow;

    public LicenseActivationWindow(ILicensingWorkflowService workflow)
    {
        InitializeComponent();
        WindowThemeService.Apply(this);
        _workflow = workflow;
    }

    private async void TrialButton_Click(object sender, RoutedEventArgs e)
    {
        await RunLicenseActionAsync(async ct =>
        {
            var email = string.IsNullOrWhiteSpace(EmailTextBox.Text) ? null : EmailTextBox.Text.Trim();
            var password = string.IsNullOrWhiteSpace(PasswordBox.Password) ? null : PasswordBox.Password;
            await _workflow.StartTrialAsync(email, password, ct).ConfigureAwait(true);
        }).ConfigureAwait(true);
    }

    private async void ActivateButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(LicenseKeyTextBox.Text))
        {
            StatusTextBlock.Text = "Lisans anahtarı gir.";
            return;
        }

        await RunLicenseActionAsync(ct => _workflow.ActivateLicenseAsync(LicenseKeyTextBox.Text.Trim(), ct)).ConfigureAwait(true);
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(EmailTextBox.Text) || string.IsNullOrWhiteSpace(PasswordBox.Password))
        {
            StatusTextBlock.Text = "E-posta ve parola gir.";
            return;
        }

        await RunLicenseActionAsync(ct => _workflow.LoginAsync(EmailTextBox.Text.Trim(), PasswordBox.Password, ct)).ConfigureAwait(true);
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private async Task RunLicenseActionAsync(Func<CancellationToken, Task> action)
    {
        SetBusy(true);
        StatusTextBlock.Text = "Sunucu ile lisans doğrulanıyor...";
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            await action(cts.Token).ConfigureAwait(true);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = ex.Message;
            SetBusy(false);
        }
    }

    private void SetBusy(bool isBusy)
    {
        TrialButton.IsEnabled = !isBusy;
        LoginButton.IsEnabled = !isBusy;
        ActivateButton.IsEnabled = !isBusy;
    }
}
