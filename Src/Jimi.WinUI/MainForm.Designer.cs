namespace Jimi.WinUI
{
    partial class MainForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            mainLayout = new TableLayoutPanel();
            conversationTextBox = new TextBox();
            promptTextBox = new TextBox();
            sendButton = new Button();
            mainLayout.SuspendLayout();
            SuspendLayout();
            // 
            // mainLayout
            // 
            mainLayout.ColumnCount = 2;
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100F));
            mainLayout.Controls.Add(conversationTextBox, 0, 0);
            mainLayout.Controls.Add(promptTextBox, 0, 1);
            mainLayout.Controls.Add(sendButton, 1, 1);
            mainLayout.Dock = DockStyle.Fill;
            mainLayout.Location = new Point(12, 12);
            mainLayout.Name = "mainLayout";
            mainLayout.RowCount = 2;
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            mainLayout.Size = new Size(1118, 703);
            mainLayout.TabIndex = 0;
            // 
            // conversationTextBox
            // 
            conversationTextBox.BackColor = SystemColors.Window;
            mainLayout.SetColumnSpan(conversationTextBox, 2);
            conversationTextBox.Dock = DockStyle.Fill;
            conversationTextBox.Font = new Font("Segoe UI", 10F);
            conversationTextBox.Location = new Point(0, 0);
            conversationTextBox.Margin = new Padding(0, 0, 0, 8);
            conversationTextBox.Multiline = true;
            conversationTextBox.Name = "conversationTextBox";
            conversationTextBox.ReadOnly = true;
            conversationTextBox.ScrollBars = ScrollBars.Vertical;
            conversationTextBox.Size = new Size(1118, 645);
            conversationTextBox.TabIndex = 0;
            conversationTextBox.TabStop = false;
            // 
            // promptTextBox
            // 
            promptTextBox.AcceptsReturn = true;
            promptTextBox.Dock = DockStyle.Fill;
            promptTextBox.Font = new Font("Segoe UI", 10F);
            promptTextBox.Location = new Point(0, 653);
            promptTextBox.Margin = new Padding(0, 0, 8, 0);
            promptTextBox.Multiline = true;
            promptTextBox.Name = "promptTextBox";
            promptTextBox.PlaceholderText = "Type a message. Press Enter for a new line.";
            promptTextBox.ScrollBars = ScrollBars.Vertical;
            promptTextBox.Size = new Size(1010, 50);
            promptTextBox.TabIndex = 1;
            // 
            // sendButton
            // 
            sendButton.Dock = DockStyle.Fill;
            sendButton.Font = new Font("Segoe UI", 10F);
            sendButton.Location = new Point(1018, 653);
            sendButton.Margin = new Padding(0);
            sendButton.Name = "sendButton";
            sendButton.Size = new Size(100, 50);
            sendButton.TabIndex = 2;
            sendButton.Text = "Send";
            sendButton.UseVisualStyleBackColor = true;
            sendButton.Click += sendButton_Click;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1142, 727);
            Controls.Add(mainLayout);
            MinimumSize = new Size(640, 400);
            Name = "MainForm";
            Padding = new Padding(12);
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Jimi";
            Load += MainForm_Load;
            mainLayout.ResumeLayout(false);
            mainLayout.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private TableLayoutPanel mainLayout;
        private TextBox conversationTextBox;
        private TextBox promptTextBox;
        private Button sendButton;
    }
}
