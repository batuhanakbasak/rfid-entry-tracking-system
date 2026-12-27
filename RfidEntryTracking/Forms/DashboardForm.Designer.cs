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
            this.btnExit = new System.Windows.Forms.Button();
            this.lblInsideCount = new System.Windows.Forms.Label();
            this.lblScanStatus = new System.Windows.Forms.Label();
            this.lblInsideTitle = new System.Windows.Forms.Label();
            this.btnCloseVisit = new System.Windows.Forms.Button();
            this.gridInside = new System.Windows.Forms.DataGridView();
            this.lblLogTitle = new System.Windows.Forms.Label();
            this.lstScanLog = new System.Windows.Forms.ListBox();
            ((System.ComponentModel.ISupportInitialize)(this.gridInside)).BeginInit();
            this.SuspendLayout();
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
            this.btnRefreshPorts.Size = new System.Drawing.Size(90, 23);
            this.btnRefreshPorts.TabIndex = 1;
            this.btnRefreshPorts.Text = "Refresh";
            this.btnRefreshPorts.UseVisualStyleBackColor = true;
            this.btnRefreshPorts.Click += new System.EventHandler(this.btnRefreshPorts_Click);
            //
            // btnConnect
            //
            this.btnConnect.Location = new System.Drawing.Point(234, 11);
            this.btnConnect.Name = "btnConnect";
            this.btnConnect.Size = new System.Drawing.Size(90, 23);
            this.btnConnect.TabIndex = 2;
            this.btnConnect.Text = "Connect";
            this.btnConnect.UseVisualStyleBackColor = true;
            this.btnConnect.Click += new System.EventHandler(this.btnConnect_Click);
            //
            // btnDisconnect
            //
            this.btnDisconnect.Location = new System.Drawing.Point(330, 11);
            this.btnDisconnect.Name = "btnDisconnect";
            this.btnDisconnect.Size = new System.Drawing.Size(90, 23);
            this.btnDisconnect.TabIndex = 3;
            this.btnDisconnect.Text = "Disconnect";
            this.btnDisconnect.UseVisualStyleBackColor = true;
            this.btnDisconnect.Click += new System.EventHandler(this.btnDisconnect_Click);
            //
            // lblConnectionStatus
            //
            this.lblConnectionStatus.AutoSize = true;
            this.lblConnectionStatus.Location = new System.Drawing.Point(430, 16);
            this.lblConnectionStatus.Name = "lblConnectionStatus";
            this.lblConnectionStatus.Size = new System.Drawing.Size(35, 13);
            this.lblConnectionStatus.TabIndex = 4;
            this.lblConnectionStatus.Text = "Not connected";
            //
            // btnOpenManagement
            //
            this.btnOpenManagement.Location = new System.Drawing.Point(12, 50);
            this.btnOpenManagement.Name = "btnOpenManagement";
            this.btnOpenManagement.Size = new System.Drawing.Size(120, 30);
            this.btnOpenManagement.TabIndex = 5;
            this.btnOpenManagement.Text = "Management";
            this.btnOpenManagement.UseVisualStyleBackColor = true;
            this.btnOpenManagement.Click += new System.EventHandler(this.btnOpenManagement_Click);
            //
            // btnOpenStatistics
            //
            this.btnOpenStatistics.Location = new System.Drawing.Point(138, 50);
            this.btnOpenStatistics.Name = "btnOpenStatistics";
            this.btnOpenStatistics.Size = new System.Drawing.Size(120, 30);
            this.btnOpenStatistics.TabIndex = 6;
            this.btnOpenStatistics.Text = "Statistics";
            this.btnOpenStatistics.UseVisualStyleBackColor = true;
            this.btnOpenStatistics.Click += new System.EventHandler(this.btnOpenStatistics_Click);
            //
            // btnExit
            //
            this.btnExit.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnExit.Location = new System.Drawing.Point(768, 50);
            this.btnExit.Name = "btnExit";
            this.btnExit.Size = new System.Drawing.Size(120, 30);
            this.btnExit.TabIndex = 7;
            this.btnExit.Text = "Exit";
            this.btnExit.UseVisualStyleBackColor = true;
            this.btnExit.Click += new System.EventHandler(this.btnExit_Click);
            //
            // lblInsideCount
            //
            this.lblInsideCount.AutoSize = true;
            this.lblInsideCount.Location = new System.Drawing.Point(280, 58);
            this.lblInsideCount.Name = "lblInsideCount";
            this.lblInsideCount.Size = new System.Drawing.Size(35, 13);
            this.lblInsideCount.TabIndex = 8;
            this.lblInsideCount.Text = "Inside: -";
            //
            // lblScanStatus
            //
            this.lblScanStatus.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lblScanStatus.Font = new System.Drawing.Font("Segoe UI Semibold", 11F, System.Drawing.FontStyle.Bold);
            this.lblScanStatus.Location = new System.Drawing.Point(12, 92);
            this.lblScanStatus.Name = "lblScanStatus";
            this.lblScanStatus.Padding = new System.Windows.Forms.Padding(10, 0, 0, 0);
            this.lblScanStatus.Size = new System.Drawing.Size(876, 32);
            this.lblScanStatus.TabIndex = 9;
            this.lblScanStatus.Text = "Waiting for a card...";
            this.lblScanStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // lblInsideTitle
            //
            this.lblInsideTitle.AutoSize = true;
            this.lblInsideTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 10F, System.Drawing.FontStyle.Bold);
            this.lblInsideTitle.Location = new System.Drawing.Point(12, 138);
            this.lblInsideTitle.Name = "lblInsideTitle";
            this.lblInsideTitle.Size = new System.Drawing.Size(120, 19);
            this.lblInsideTitle.TabIndex = 10;
            this.lblInsideTitle.Text = "Currently inside";
            //
            // btnCloseVisit
            //
            this.btnCloseVisit.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnCloseVisit.Enabled = false;
            this.btnCloseVisit.Location = new System.Drawing.Point(768, 132);
            this.btnCloseVisit.Name = "btnCloseVisit";
            this.btnCloseVisit.Size = new System.Drawing.Size(120, 26);
            this.btnCloseVisit.TabIndex = 11;
            this.btnCloseVisit.Text = "Close Visit...";
            this.btnCloseVisit.UseVisualStyleBackColor = true;
            this.btnCloseVisit.Click += new System.EventHandler(this.btnCloseVisit_Click);
            //
            // gridInside
            //
            this.gridInside.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.gridInside.Location = new System.Drawing.Point(12, 164);
            this.gridInside.Name = "gridInside";
            this.gridInside.Size = new System.Drawing.Size(876, 190);
            this.gridInside.TabIndex = 12;
            //
            // lblLogTitle
            //
            this.lblLogTitle.AutoSize = true;
            this.lblLogTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 10F, System.Drawing.FontStyle.Bold);
            this.lblLogTitle.Location = new System.Drawing.Point(12, 366);
            this.lblLogTitle.Name = "lblLogTitle";
            this.lblLogTitle.Size = new System.Drawing.Size(120, 19);
            this.lblLogTitle.TabIndex = 13;
            this.lblLogTitle.Text = "Scan log (last 200)";
            //
            // lstScanLog
            //
            this.lstScanLog.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lstScanLog.FormattingEnabled = true;
            this.lstScanLog.Location = new System.Drawing.Point(12, 390);
            this.lstScanLog.Name = "lstScanLog";
            this.lstScanLog.Size = new System.Drawing.Size(876, 238);
            this.lstScanLog.TabIndex = 14;
            //
            // DashboardForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(900, 640);
            this.Controls.Add(this.lstScanLog);
            this.Controls.Add(this.lblLogTitle);
            this.Controls.Add(this.gridInside);
            this.Controls.Add(this.btnCloseVisit);
            this.Controls.Add(this.lblInsideTitle);
            this.Controls.Add(this.lblScanStatus);
            this.Controls.Add(this.btnExit);
            this.Controls.Add(this.lblInsideCount);
            this.Controls.Add(this.btnOpenStatistics);
            this.Controls.Add(this.btnOpenManagement);
            this.Controls.Add(this.lblConnectionStatus);
            this.Controls.Add(this.btnDisconnect);
            this.Controls.Add(this.btnConnect);
            this.Controls.Add(this.btnRefreshPorts);
            this.Controls.Add(this.cmbSerialPorts);
            this.MinimumSize = new System.Drawing.Size(760, 560);
            this.Name = "DashboardForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Dashboard";
            this.Load += new System.EventHandler(this.DashboardForm_Load);
            this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.DashboardForm_FormClosed);
            ((System.ComponentModel.ISupportInitialize)(this.gridInside)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.ComboBox cmbSerialPorts;
        private System.Windows.Forms.Button btnRefreshPorts;
        private System.Windows.Forms.Button btnConnect;
        private System.Windows.Forms.Button btnDisconnect;
        private System.Windows.Forms.Label lblConnectionStatus;
        private System.Windows.Forms.Button btnOpenManagement;
        private System.Windows.Forms.Button btnOpenStatistics;
        private System.Windows.Forms.Button btnExit;
        private System.Windows.Forms.Label lblInsideCount;
        private System.Windows.Forms.Label lblScanStatus;
        private System.Windows.Forms.Label lblInsideTitle;
        private System.Windows.Forms.Button btnCloseVisit;
        private System.Windows.Forms.DataGridView gridInside;
        private System.Windows.Forms.Label lblLogTitle;
        private System.Windows.Forms.ListBox lstScanLog;
    }
}
