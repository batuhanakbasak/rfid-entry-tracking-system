namespace RfidEntryTracking
{
    partial class DashboardForm
    {
        /// <summary>
        ///Gerekli tasarımcı değişkeni.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///Kullanılan tüm kaynakları temizleyin.
        /// </summary>
        ///<param name="disposing">yönetilen kaynaklar dispose edilmeliyse doğru; aksi halde yanlış.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer üretilen kod

        /// <summary>
        /// Tasarımcı desteği için gerekli metot - bu metodun
        ///içeriğini kod düzenleyici ile değiştirmeyin.
        /// </summary>
        private void InitializeComponent()
        {
            this.cmbSerialPorts = new System.Windows.Forms.ComboBox();
            this.btnRefreshPorts = new System.Windows.Forms.Button();
            this.btnConnect = new System.Windows.Forms.Button();
            this.btnDisconnect = new System.Windows.Forms.Button();
            this.lblConnectionStatus = new System.Windows.Forms.Label();
            this.btnOpenManagement = new System.Windows.Forms.Button();
            this.btnOpenStatistics = new System.Windows.Forms.Button();
            this.lstScanLog = new System.Windows.Forms.ListBox();
            this.lblInsideCount = new System.Windows.Forms.Label();
            this.SuspendLayout();
            //
            // btnOpenManagement
            //
            this.btnOpenManagement.Location = new System.Drawing.Point(12, 50);
            this.btnOpenManagement.Name = "btnOpenManagement";
            this.btnOpenManagement.Size = new System.Drawing.Size(120, 30);
            this.btnOpenManagement.TabIndex = 5;
            this.btnOpenManagement.Text = "Yönetim";
            this.btnOpenManagement.UseVisualStyleBackColor = true;
            this.btnOpenManagement.Click += new System.EventHandler(this.btnOpenManagement_Click);
            //
            // btnOpenStatistics
            //
            this.btnOpenStatistics.Location = new System.Drawing.Point(138, 50);
            this.btnOpenStatistics.Name = "btnOpenStatistics";
            this.btnOpenStatistics.Size = new System.Drawing.Size(120, 30);
            this.btnOpenStatistics.TabIndex = 6;
            this.btnOpenStatistics.Text = "İstatistikler";
            this.btnOpenStatistics.UseVisualStyleBackColor = true;
            this.btnOpenStatistics.Click += new System.EventHandler(this.btnOpenStatistics_Click);
            //
            // lblInsideCount
            //
            this.lblInsideCount.AutoSize = true;
            this.lblInsideCount.Location = new System.Drawing.Point(280, 58);
            this.lblInsideCount.Name = "lblInsideCount";
            this.lblInsideCount.Size = new System.Drawing.Size(35, 13);
            this.lblInsideCount.TabIndex = 8;
            this.lblInsideCount.Text = "İçeride: -";
            //
            // lstScanLog
            //
            this.lstScanLog.FormattingEnabled = true;
            this.lstScanLog.Location = new System.Drawing.Point(12, 95);
            this.lstScanLog.Name = "lstScanLog";
            this.lstScanLog.Size = new System.Drawing.Size(776, 342);
            this.lstScanLog.TabIndex = 7;
            //
            // cmbSerialPorts
            //
            this.cmbSerialPorts.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbSerialPorts.FormattingEnabled = true;
            this.cmbSerialPorts.Location = new System.Drawing.Point(12, 12);
            this.cmbSerialPorts.Name = "cmbSerialPorts";
            this.cmbSerialPorts.Size = new System.Drawing.Size(120, 21);
            this.cmbSerialPorts.TabIndex = 0;
            //
            // btnRefreshPorts
            //
            this.btnRefreshPorts.Location = new System.Drawing.Point(138, 11);
            this.btnRefreshPorts.Name = "btnRefreshPorts";
            this.btnRefreshPorts.Size = new System.Drawing.Size(75, 23);
            this.btnRefreshPorts.TabIndex = 1;
            this.btnRefreshPorts.Text = "Yenile";
            this.btnRefreshPorts.UseVisualStyleBackColor = true;
            this.btnRefreshPorts.Click += new System.EventHandler(this.btnRefreshPorts_Click);
            //
            // btnConnect
            //
            this.btnConnect.Location = new System.Drawing.Point(219, 11);
            this.btnConnect.Name = "btnConnect";
            this.btnConnect.Size = new System.Drawing.Size(75, 23);
            this.btnConnect.TabIndex = 2;
            this.btnConnect.Text = "Bağlan";
            this.btnConnect.UseVisualStyleBackColor = true;
            this.btnConnect.Click += new System.EventHandler(this.btnConnect_Click);
            //
            // btnDisconnect
            //
            this.btnDisconnect.Location = new System.Drawing.Point(300, 11);
            this.btnDisconnect.Name = "btnDisconnect";
            this.btnDisconnect.Size = new System.Drawing.Size(90, 23);
            this.btnDisconnect.TabIndex = 3;
            this.btnDisconnect.Text = "Bağlantıyı Kes";
            this.btnDisconnect.UseVisualStyleBackColor = true;
            this.btnDisconnect.Click += new System.EventHandler(this.btnDisconnect_Click);
            //
            // lblConnectionStatus
            //
            this.lblConnectionStatus.AutoSize = true;
            this.lblConnectionStatus.Location = new System.Drawing.Point(400, 16);
            this.lblConnectionStatus.Name = "lblConnectionStatus";
            this.lblConnectionStatus.Size = new System.Drawing.Size(35, 13);
            this.lblConnectionStatus.TabIndex = 4;
            this.lblConnectionStatus.Text = "Bağlı değil";
            //
            // DashboardForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(800, 450);
            this.Controls.Add(this.lblInsideCount);
            this.Controls.Add(this.lstScanLog);
            this.Controls.Add(this.btnOpenStatistics);
            this.Controls.Add(this.btnOpenManagement);
            this.Controls.Add(this.lblConnectionStatus);
            this.Controls.Add(this.btnDisconnect);
            this.Controls.Add(this.btnConnect);
            this.Controls.Add(this.btnRefreshPorts);
            this.Controls.Add(this.cmbSerialPorts);
            this.Name = "DashboardForm";
            this.Text = "Dashboard";
            this.Load += new System.EventHandler(this.DashboardForm_Load);
            this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.DashboardForm_FormClosed);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.ComboBox cmbSerialPorts;
        private System.Windows.Forms.Button btnRefreshPorts;
        private System.Windows.Forms.Button btnConnect;
        private System.Windows.Forms.Button btnDisconnect;
        private System.Windows.Forms.Label lblConnectionStatus;
        private System.Windows.Forms.Button btnOpenManagement;
        private System.Windows.Forms.Button btnOpenStatistics;
        private System.Windows.Forms.ListBox lstScanLog;
        private System.Windows.Forms.Label lblInsideCount;
    }
}
