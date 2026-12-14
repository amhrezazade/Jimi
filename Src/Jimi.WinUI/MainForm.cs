using Jimi.Core;
using Jimi.Core.Agent;

namespace Jimi.WinUI
{
    public partial class MainForm : Form
    {
        private readonly JimiAgent _agent;
        private readonly CancellationTokenSource _cancellation = new();

        public MainForm()
            : this(JimiComposition.CreateAgent())
        {
        }

        public MainForm(JimiAgent agent)
        {
            _agent = agent;
            InitializeComponent();
            ShowWelcomeMessage();
        }

        private void ShowWelcomeMessage()
        {
            conversationTextBox.Text =
                "Jimi:" + Environment.NewLine +
                "Hello. Type a message below and click Send." +
                Environment.NewLine +
                "I use the configured AI provider for chat and can call registered tools when supported.";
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
                string reply = await _agent.RunAsync(prompt, _cancellation.Token);
                AppendMessage("Jimi", reply);
            }
            catch (OperationCanceledException) when (_cancellation.IsCancellationRequested)
            {
                // The form is closing. Do not update the UI.
            }
            catch (Exception)
            {
                AppendMessage("Jimi", "Unable to reach the configured AI service. Check the provider settings and connection.");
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
            _agent.Dispose();
            base.OnFormClosed(e);
        }

        private void MainForm_Load(object sender, EventArgs e)
        {

        }
    }
}
