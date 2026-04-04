
namespace Demo_CSharp
{
    partial class Form1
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
            this.label1 = new System.Windows.Forms.Label();
            this.textBox_address = new System.Windows.Forms.TextBox();
            this.btn_connect = new System.Windows.Forms.Button();
            this.textBox_command = new System.Windows.Forms.TextBox();
            this.label2 = new System.Windows.Forms.Label();
            this.btn_send = new System.Windows.Forms.Button();
            this.btn_read = new System.Windows.Forms.Button();
            this.btn_sendAndRead = new System.Windows.Forms.Button();
            this.richTextBox_log = new System.Windows.Forms.RichTextBox();
            this.label3 = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(22, 22);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(122, 17);
            this.label1.TabIndex = 0;
            this.label1.Text = "Instrument Address";
            // 
            // textBox_address
            // 
            this.textBox_address.Location = new System.Drawing.Point(162, 19);
            this.textBox_address.Name = "textBox_address";
            this.textBox_address.Size = new System.Drawing.Size(362, 23);
            this.textBox_address.TabIndex = 1;
            // 
            // btn_connect
            // 
            this.btn_connect.Location = new System.Drawing.Point(548, 19);
            this.btn_connect.Name = "btn_connect";
            this.btn_connect.Size = new System.Drawing.Size(75, 23);
            this.btn_connect.TabIndex = 2;
            this.btn_connect.Text = "Connect";
            this.btn_connect.UseVisualStyleBackColor = true;
            this.btn_connect.Click += new System.EventHandler(this.btn_connect_Click);
            // 
            // textBox_command
            // 
            this.textBox_command.Location = new System.Drawing.Point(162, 85);
            this.textBox_command.Name = "textBox_command";
            this.textBox_command.Size = new System.Drawing.Size(362, 23);
            this.textBox_command.TabIndex = 4;
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(22, 88);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(68, 17);
            this.label2.TabIndex = 3;
            this.label2.Text = "Command";
            // 
            // btn_send
            // 
            this.btn_send.Location = new System.Drawing.Point(171, 138);
            this.btn_send.Name = "btn_send";
            this.btn_send.Size = new System.Drawing.Size(116, 23);
            this.btn_send.TabIndex = 5;
            this.btn_send.Text = "Send Command";
            this.btn_send.UseVisualStyleBackColor = true;
            this.btn_send.Click += new System.EventHandler(this.btn_send_Click);
            // 
            // btn_read
            // 
            this.btn_read.Location = new System.Drawing.Point(302, 138);
            this.btn_read.Name = "btn_read";
            this.btn_read.Size = new System.Drawing.Size(113, 23);
            this.btn_read.TabIndex = 6;
            this.btn_read.Text = "Read Response";
            this.btn_read.UseVisualStyleBackColor = true;
            this.btn_read.Click += new System.EventHandler(this.btn_read_Click);
            // 
            // btn_sendAndRead
            // 
            this.btn_sendAndRead.Location = new System.Drawing.Point(432, 138);
            this.btn_sendAndRead.Name = "btn_sendAndRead";
            this.btn_sendAndRead.Size = new System.Drawing.Size(92, 23);
            this.btn_sendAndRead.TabIndex = 7;
            this.btn_sendAndRead.Text = "Send & Read";
            this.btn_sendAndRead.UseVisualStyleBackColor = true;
            this.btn_sendAndRead.Click += new System.EventHandler(this.btn_sendAndRead_Click);
            // 
            // richTextBox_log
            // 
            this.richTextBox_log.Location = new System.Drawing.Point(22, 214);
            this.richTextBox_log.Name = "richTextBox_log";
            this.richTextBox_log.ReadOnly = true;
            this.richTextBox_log.Size = new System.Drawing.Size(601, 142);
            this.richTextBox_log.TabIndex = 8;
            this.richTextBox_log.Text = "";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(22, 194);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(65, 17);
            this.label3.TabIndex = 9;
            this.label3.Text = "Response";
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(645, 368);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.richTextBox_log);
            this.Controls.Add(this.btn_sendAndRead);
            this.Controls.Add(this.btn_read);
            this.Controls.Add(this.btn_send);
            this.Controls.Add(this.textBox_command);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.btn_connect);
            this.Controls.Add(this.textBox_address);
            this.Controls.Add(this.label1);
            this.Name = "Form1";
            this.Text = "DemoCSharp";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.TextBox textBox_address;
        private System.Windows.Forms.Button btn_connect;
        private System.Windows.Forms.TextBox textBox_command;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Button btn_send;
        private System.Windows.Forms.Button btn_read;
        private System.Windows.Forms.Button btn_sendAndRead;
        private System.Windows.Forms.RichTextBox richTextBox_log;
        private System.Windows.Forms.Label label3;
    }
}

