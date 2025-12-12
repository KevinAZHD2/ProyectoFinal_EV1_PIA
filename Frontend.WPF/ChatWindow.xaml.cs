using Frontend.WPF.Services;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Frontend.WPF
{
    public partial class ChatWindow : Window
    {
        public ObservableCollection<ChatMessage> Messages { get; set; }
        private string? _sessionId;
        
        private const string MENSAJE_BIENVENIDA = "Hola soy otAIku, experto en el catálogo de Anime Manager, ¿qué necesitas?";

        public ChatWindow()
        {
            InitializeComponent();
            Messages = new ObservableCollection<ChatMessage>();
            icMessages.ItemsSource = Messages;

            InitializeSession();
        }

        private async void InitializeSession()
        {
            loadingOverlay.Visibility = Visibility.Visible;
            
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
                loadingOverlay.Visibility = Visibility.Collapsed;
                txtMessage.Focus();
            }
        }

        private async void BtnNuevoChat_Click(object sender, RoutedEventArgs e)
        {
            // Sin confirmación - cambio instantáneo
            await ApiService.EndChatSessionAsync();
            Messages.Clear();
            InitializeSession();
        }

        private async void BtnSend_Click(object sender, RoutedEventArgs e)
        {
            await SendMessageAsync();
        }

        private async void TxtMessage_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await SendMessageAsync();
            }
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        }

        protected override async void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            await ApiService.EndChatSessionAsync();
        }

        private async Task SendMessageAsync()
        {
            string text = txtMessage.Text.Trim();
            if (string.IsNullOrEmpty(text)) return;

            AddMessage("Tu", text, false);
            txtMessage.Clear();

            loadingOverlay.Visibility = Visibility.Visible;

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
                loadingOverlay.Visibility = Visibility.Collapsed;
                scrollViewer.ScrollToBottom();
                txtMessage.Focus();
            }
        }

        private void AddMessage(string role, string content, bool isAi)
        {
            Messages.Add(new ChatMessage
            {
                Role = role,
                Content = content,
                Alignment = isAi ? HorizontalAlignment.Left : HorizontalAlignment.Right,
                Color = GetBrushFromHex(isAi ? "#3A5A5A" : "#1976D2")
            });

            Dispatcher.InvokeAsync(() => scrollViewer.ScrollToBottom(),
                System.Windows.Threading.DispatcherPriority.Background);
        }

        private Brush GetBrushFromHex(string hexColor)
        {
            return (Brush)new BrushConverter().ConvertFromString(hexColor);
        }
    }

    public class ChatMessage
    {
        public string Role { get; set; }
        public string Content { get; set; }
        public HorizontalAlignment Alignment { get; set; }
        public Brush Color { get; set; }
    }
}
