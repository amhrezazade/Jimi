using Jimi.Core.Chat;

namespace Jimi.WinUI
{
    public partial class MainForm : Form
    {
        private readonly JimiChatService _chatService;
        private readonly CancellationTokenSource _cancellation = new();

        public MainForm()
            : this(new JimiChatService(new ChatClient()))
        {
        }

        public MainForm(JimiChatService chatService)
        {
            _chatService = chatService;
            InitializeComponent();
            ShowWelcomeMessage();
        }

        private void ShowWelcomeMessage()
        {
            conversationTextBox.Text =
                "Jimi:" + Environment.NewLine +
                "Hello. This is the Stage 1 chat window. Type a message below and click Send." +
                Environment.NewLine +
                "I am not connected to Ollama yet.";
        }

        private async void sendButton_Click(object sender, EventArgs e)
        {
            string prompt = promptTextBox.Text.Trim();
            if (prompt.Length == 0)
            {
                return;
            }

            AppendMessage("You", prompt);
            promptTextBox.Clear();
            sendButton.Enabled = false;

            try
            {
                string reply = await _chatService.SendMessageAsync(prompt, _cancellation.Token);
                AppendMessage("Jimi", reply);
            }
            catch (OperationCanceledException) when (_cancellation.IsCancellationRequested)
            {
                // The form is closing. Do not update the UI.
            }
            catch (Exception)
            {
                AppendMessage("Jimi", "Unable to connect to Ollama. Make sure Ollama is running.");
            }
            finally
            {
                if (!IsDisposed && sendButton.IsHandleCreated)
                {
                    sendButton.Enabled = true;
                    promptTextBox.Focus();
                }
            }
        }

        private void AppendMessage(string speaker, string message)
        {
            conversationTextBox.AppendText(Environment.NewLine + Environment.NewLine);
            conversationTextBox.AppendText(speaker + ":" + Environment.NewLine + message);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _cancellation.Cancel();
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _cancellation.Dispose();
            _chatService.Dispose();
            base.OnFormClosed(e);
        }

        private void MainForm_Load(object sender, EventArgs e)
        {

        }
    }
}
