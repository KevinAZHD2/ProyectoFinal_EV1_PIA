using Frontend.MAUI.Services;

namespace Frontend.MAUI
{
    public partial class ChatPage : ContentPage
    {
        private string? _sessionId;
        private const string MENSAJE_BIENVENIDA = "Hola soy otAIku, experto en el catálogo de Anime Manager, ¿qué necesitas?";

        public ChatPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await InitializeSessionAsync();
        }

        protected override async void OnDisappearing()
        {
            base.OnDisappearing();
            await ApiService.EndChatSessionAsync();
        }

        private async Task InitializeSessionAsync()
        {
            loadingOverlay.IsVisible = true;

            try
            {
                await ApiService.CreateChatSessionAsync();
                _sessionId = ApiService.CurrentSessionId;
                AddMessage("otAIku", MENSAJE_BIENVENIDA, true);
            }
            catch
            {
                AddMessage("otAIku", MENSAJE_BIENVENIDA, true);
            }
            finally
            {
                loadingOverlay.IsVisible = false;
                txtMessage.Focus();
            }
        }

        private async void OnNuevoChatClicked(object sender, TappedEventArgs e)
        {
            await ApiService.EndChatSessionAsync();
            messagesContainer.Children.Clear();
            await InitializeSessionAsync();
        }

        private async void OnEnviarClicked(object sender, TappedEventArgs e)
        {
            await SendMessageAsync();
        }

        private async void OnMessageCompleted(object sender, EventArgs e)
        {
            await SendMessageAsync();
        }

        private async void OnVolverClicked(object sender, TappedEventArgs e)
        {
            await Navigation.PopAsync(false);
        }

        private async Task SendMessageAsync()
        {
            string text = txtMessage.Text?.Trim() ?? "";
            if (string.IsNullOrEmpty(text)) return;

            AddMessage("Tú", text, false);
            txtMessage.Text = "";

            loadingOverlay.IsVisible = true;

            try
            {
                string response = await ApiService.ChatAsync(text, _sessionId);
                AddMessage("otAIku", response, true);
            }
            catch (Exception ex)
            {
                AddMessage("Sistema", $"Error: {ex.Message}", true);
            }
            finally
            {
                loadingOverlay.IsVisible = false;
                await ScrollToBottomAsync();
                txtMessage.Focus();
            }
        }

        private void AddMessage(string role, string content, bool isAi)
        {
            var messageContainer = new Border
            {
                BackgroundColor = Color.FromArgb(isAi ? "#3A5A5A" : "#1976D2"),
                Padding = new Thickness(15),
                Margin = new Thickness(isAi ? 0 : 50, 0, isAi ? 50 : 0, 0),
                HorizontalOptions = isAi ? LayoutOptions.Start : LayoutOptions.End,
                MaximumWidthRequest = 500,
                StrokeThickness = 0
            };
            messageContainer.StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 };

            // Agregar sombra sutil
            messageContainer.Shadow = new Shadow
            {
                Brush = Brush.Black,
                Offset = new Point(0, 2),
                Radius = 8,
                Opacity = 0.3f
            };

            var stackLayout = new VerticalStackLayout { Spacing = 5 };

            var roleLabel = new Label
            {
                Text = role,
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb(isAi ? "#A8D8D8" : "#BBDEFB")
            };

            var contentLabel = new Label
            {
                Text = content,
                FontSize = 15,
                TextColor = Color.FromArgb("#EEEEEE"),
                LineHeight = 1.4
            };

            stackLayout.Children.Add(roleLabel);
            stackLayout.Children.Add(contentLabel);
            messageContainer.Content = stackLayout;

            messagesContainer.Children.Add(messageContainer);

            // Scroll automático
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await Task.Delay(50);
                await ScrollToBottomAsync();
            });
        }

        private async Task ScrollToBottomAsync()
        {
            await scrollMessages.ScrollToAsync(0, messagesContainer.Height, true);
        }
    }
}
