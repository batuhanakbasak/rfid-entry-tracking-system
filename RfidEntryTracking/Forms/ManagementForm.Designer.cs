namespace RfidEntryTracking
{
    partial class ManagementForm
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
            this.components = new System.ComponentModel.Container();
            this.tabManagement = new System.Windows.Forms.TabControl();
            this.tabPageOffices = new System.Windows.Forms.TabPage();
            this.lblOfficeSearch = new System.Windows.Forms.Label();
            this.txtOfficeSearch = new System.Windows.Forms.TextBox();
            this.dgvOffices = new System.Windows.Forms.DataGridView();
            this.colOfficeId = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colOfficeName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colOfficeStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.cmsOffices = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.mnuOfficeAdd = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuOfficeSave = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuOfficeToggleActive = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuOfficeSeparator = new System.Windows.Forms.ToolStripSeparator();
            this.mnuOfficeDelete = new System.Windows.Forms.ToolStripMenuItem();
            this.grpOfficeDetails = new System.Windows.Forms.GroupBox();
            this.lblOfficeName = new System.Windows.Forms.Label();
            this.txtOfficeName = new System.Windows.Forms.TextBox();
            this.chkOfficeActive = new System.Windows.Forms.CheckBox();
            this.btnOfficeAdd = new System.Windows.Forms.Button();
            this.btnOfficeSave = new System.Windows.Forms.Button();
            this.btnOfficeDelete = new System.Windows.Forms.Button();
            this.tabManagement.SuspendLayout();
            this.tabPageOffices.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvOffices)).BeginInit();
            this.cmsOffices.SuspendLayout();
            this.grpOfficeDetails.SuspendLayout();
            this.SuspendLayout();
            //
            // tabManagement
            //
            this.tabManagement.Controls.Add(this.tabPageOffices);
            this.tabManagement.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabManagement.Location = new System.Drawing.Point(0, 0);
            this.tabManagement.Name = "tabManagement";
            this.tabManagement.SelectedIndex = 0;
            this.tabManagement.Size = new System.Drawing.Size(900, 560);
            this.tabManagement.TabIndex = 0;
            //
            // tabPageOffices
            //
            this.tabPageOffices.Controls.Add(this.lblOfficeSearch);
            this.tabPageOffices.Controls.Add(this.txtOfficeSearch);
            this.tabPageOffices.Controls.Add(this.dgvOffices);
            this.tabPageOffices.Controls.Add(this.grpOfficeDetails);
            this.tabPageOffices.Location = new System.Drawing.Point(4, 22);
            this.tabPageOffices.Name = "tabPageOffices";
            this.tabPageOffices.Padding = new System.Windows.Forms.Padding(3);
            this.tabPageOffices.Size = new System.Drawing.Size(892, 534);
            this.tabPageOffices.TabIndex = 0;
            this.tabPageOffices.Text = "Ofisler";
            this.tabPageOffices.UseVisualStyleBackColor = true;
            //
            // lblOfficeSearch
            //
            this.lblOfficeSearch.AutoSize = true;
            this.lblOfficeSearch.Location = new System.Drawing.Point(12, 15);
            this.lblOfficeSearch.Name = "lblOfficeSearch";
            this.lblOfficeSearch.Size = new System.Drawing.Size(98, 13);
            this.lblOfficeSearch.TabIndex = 0;
            this.lblOfficeSearch.Text = "Ara (ad veya Id):";
            //
            // txtOfficeSearch
            //
            this.txtOfficeSearch.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtOfficeSearch.Location = new System.Drawing.Point(120, 12);
            this.txtOfficeSearch.MaxLength = 120;
            this.txtOfficeSearch.Name = "txtOfficeSearch";
            this.txtOfficeSearch.Size = new System.Drawing.Size(452, 20);
            this.txtOfficeSearch.TabIndex = 1;
            this.txtOfficeSearch.TextChanged += new System.EventHandler(this.txtOfficeSearch_TextChanged);
            //
            // dgvOffices
            //
            this.dgvOffices.AllowUserToAddRows = false;
            this.dgvOffices.AllowUserToDeleteRows = false;
            this.dgvOffices.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dgvOffices.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvOffices.BackgroundColor = System.Drawing.SystemColors.Window;
            this.dgvOffices.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvOffices.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colOfficeId,
            this.colOfficeName,
            this.colOfficeStatus});
            this.dgvOffices.ContextMenuStrip = this.cmsOffices;
            this.dgvOffices.Location = new System.Drawing.Point(12, 42);
            this.dgvOffices.MultiSelect = false;
            this.dgvOffices.Name = "dgvOffices";
            this.dgvOffices.ReadOnly = true;
            this.dgvOffices.RowHeadersVisible = false;
            this.dgvOffices.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvOffices.Size = new System.Drawing.Size(560, 480);
            this.dgvOffices.TabIndex = 2;
            this.dgvOffices.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvOffices_CellFormatting);
            this.dgvOffices.SelectionChanged += new System.EventHandler(this.dgvOffices_SelectionChanged);
            //
            // colOfficeId
            //
            this.colOfficeId.DataPropertyName = "OfficeId";
            this.colOfficeId.FillWeight = 15F;
            this.colOfficeId.HeaderText = "Id";
            this.colOfficeId.Name = "colOfficeId";
            this.colOfficeId.ReadOnly = true;
            //
            // colOfficeName
            //
            this.colOfficeName.DataPropertyName = "Name";
            this.colOfficeName.FillWeight = 65F;
            this.colOfficeName.HeaderText = "Ofis Adı";
            this.colOfficeName.Name = "colOfficeName";
            this.colOfficeName.ReadOnly = true;
            //
            // colOfficeStatus
            //
            this.colOfficeStatus.DataPropertyName = "Status";
            this.colOfficeStatus.FillWeight = 20F;
            this.colOfficeStatus.HeaderText = "Durum";
            this.colOfficeStatus.Name = "colOfficeStatus";
            this.colOfficeStatus.ReadOnly = true;
            //
            // cmsOffices
            //
            this.cmsOffices.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.mnuOfficeAdd,
            this.mnuOfficeSave,
            this.mnuOfficeToggleActive,
            this.mnuOfficeSeparator,
            this.mnuOfficeDelete});
            this.cmsOffices.Name = "cmsOffices";
            this.cmsOffices.Size = new System.Drawing.Size(130, 98);
            this.cmsOffices.Opening += new System.ComponentModel.CancelEventHandler(this.cmsOffices_Opening);
            //
            // mnuOfficeAdd
            //
            this.mnuOfficeAdd.Name = "mnuOfficeAdd";
            this.mnuOfficeAdd.Size = new System.Drawing.Size(129, 22);
            this.mnuOfficeAdd.Text = "Ekle";
            this.mnuOfficeAdd.Click += new System.EventHandler(this.btnOfficeAdd_Click);
            //
            // mnuOfficeSave
            //
            this.mnuOfficeSave.Name = "mnuOfficeSave";
            this.mnuOfficeSave.Size = new System.Drawing.Size(129, 22);
            this.mnuOfficeSave.Text = "Kaydet";
            this.mnuOfficeSave.Click += new System.EventHandler(this.btnOfficeSave_Click);
            //
            // mnuOfficeToggleActive
            //
            this.mnuOfficeToggleActive.Name = "mnuOfficeToggleActive";
            this.mnuOfficeToggleActive.Size = new System.Drawing.Size(129, 22);
            this.mnuOfficeToggleActive.Text = "Pasif yap";
            this.mnuOfficeToggleActive.Click += new System.EventHandler(this.mnuOfficeToggleActive_Click);
            //
            // mnuOfficeSeparator
            //
            this.mnuOfficeSeparator.Name = "mnuOfficeSeparator";
            this.mnuOfficeSeparator.Size = new System.Drawing.Size(126, 6);
            //
            // mnuOfficeDelete
            //
            this.mnuOfficeDelete.Name = "mnuOfficeDelete";
            this.mnuOfficeDelete.Size = new System.Drawing.Size(129, 22);
            this.mnuOfficeDelete.Text = "Sil";
            this.mnuOfficeDelete.Click += new System.EventHandler(this.btnOfficeDelete_Click);
            //
            // grpOfficeDetails
            //
            this.grpOfficeDetails.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.grpOfficeDetails.Controls.Add(this.lblOfficeName);
            this.grpOfficeDetails.Controls.Add(this.txtOfficeName);
            this.grpOfficeDetails.Controls.Add(this.chkOfficeActive);
            this.grpOfficeDetails.Controls.Add(this.btnOfficeAdd);
            this.grpOfficeDetails.Controls.Add(this.btnOfficeSave);
            this.grpOfficeDetails.Controls.Add(this.btnOfficeDelete);
            this.grpOfficeDetails.Location = new System.Drawing.Point(584, 42);
            this.grpOfficeDetails.Name = "grpOfficeDetails";
            this.grpOfficeDetails.Size = new System.Drawing.Size(296, 170);
            this.grpOfficeDetails.TabIndex = 3;
            this.grpOfficeDetails.TabStop = false;
            this.grpOfficeDetails.Text = "Ofis Bilgileri";
            //
            // lblOfficeName
            //
            this.lblOfficeName.AutoSize = true;
            this.lblOfficeName.Location = new System.Drawing.Point(16, 30);
            this.lblOfficeName.Name = "lblOfficeName";
            this.lblOfficeName.Size = new System.Drawing.Size(47, 13);
            this.lblOfficeName.TabIndex = 0;
            this.lblOfficeName.Text = "Ofis Adı:";
            //
            // txtOfficeName
            //
            this.txtOfficeName.Location = new System.Drawing.Point(16, 48);
            this.txtOfficeName.MaxLength = 120;
            this.txtOfficeName.Name = "txtOfficeName";
            this.txtOfficeName.Size = new System.Drawing.Size(264, 20);
            this.txtOfficeName.TabIndex = 1;
            //
            // chkOfficeActive
            //
            this.chkOfficeActive.AutoSize = true;
            this.chkOfficeActive.Checked = true;
            this.chkOfficeActive.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkOfficeActive.Location = new System.Drawing.Point(16, 80);
            this.chkOfficeActive.Name = "chkOfficeActive";
            this.chkOfficeActive.Size = new System.Drawing.Size(50, 17);
            this.chkOfficeActive.TabIndex = 2;
            this.chkOfficeActive.Text = "Aktif";
            this.chkOfficeActive.UseVisualStyleBackColor = true;
            //
            // btnOfficeAdd
            //
            this.btnOfficeAdd.Location = new System.Drawing.Point(16, 116);
            this.btnOfficeAdd.Name = "btnOfficeAdd";
            this.btnOfficeAdd.Size = new System.Drawing.Size(84, 32);
            this.btnOfficeAdd.TabIndex = 3;
            this.btnOfficeAdd.Text = "Ekle";
            this.btnOfficeAdd.UseVisualStyleBackColor = true;
            this.btnOfficeAdd.Click += new System.EventHandler(this.btnOfficeAdd_Click);
            //
            // btnOfficeSave
            //
            this.btnOfficeSave.Location = new System.Drawing.Point(106, 116);
            this.btnOfficeSave.Name = "btnOfficeSave";
            this.btnOfficeSave.Size = new System.Drawing.Size(84, 32);
            this.btnOfficeSave.TabIndex = 4;
            this.btnOfficeSave.Text = "Kaydet";
            this.btnOfficeSave.UseVisualStyleBackColor = true;
            this.btnOfficeSave.Click += new System.EventHandler(this.btnOfficeSave_Click);
            //
            // btnOfficeDelete
            //
            this.btnOfficeDelete.Location = new System.Drawing.Point(196, 116);
            this.btnOfficeDelete.Name = "btnOfficeDelete";
            this.btnOfficeDelete.Size = new System.Drawing.Size(84, 32);
            this.btnOfficeDelete.TabIndex = 5;
            this.btnOfficeDelete.Text = "Sil";
            this.btnOfficeDelete.UseVisualStyleBackColor = true;
            this.btnOfficeDelete.Click += new System.EventHandler(this.btnOfficeDelete_Click);
            //
            // ManagementForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(900, 560);
            this.Controls.Add(this.tabManagement);
            this.Name = "ManagementForm";
            this.Text = "Yönetim";
            this.Load += new System.EventHandler(this.ManagementForm_Load);
            this.tabManagement.ResumeLayout(false);
            this.tabPageOffices.ResumeLayout(false);
            this.tabPageOffices.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvOffices)).EndInit();
            this.cmsOffices.ResumeLayout(false);
            this.grpOfficeDetails.ResumeLayout(false);
            this.grpOfficeDetails.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TabControl tabManagement;
        private System.Windows.Forms.TabPage tabPageOffices;
        private System.Windows.Forms.Label lblOfficeSearch;
        private System.Windows.Forms.TextBox txtOfficeSearch;
        private System.Windows.Forms.DataGridView dgvOffices;
        private System.Windows.Forms.DataGridViewTextBoxColumn colOfficeId;
        private System.Windows.Forms.DataGridViewTextBoxColumn colOfficeName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colOfficeStatus;
        private System.Windows.Forms.ContextMenuStrip cmsOffices;
        private System.Windows.Forms.ToolStripMenuItem mnuOfficeAdd;
        private System.Windows.Forms.ToolStripMenuItem mnuOfficeSave;
        private System.Windows.Forms.ToolStripMenuItem mnuOfficeToggleActive;
        private System.Windows.Forms.ToolStripSeparator mnuOfficeSeparator;
        private System.Windows.Forms.ToolStripMenuItem mnuOfficeDelete;
        private System.Windows.Forms.GroupBox grpOfficeDetails;
        private System.Windows.Forms.Label lblOfficeName;
        private System.Windows.Forms.TextBox txtOfficeName;
        private System.Windows.Forms.CheckBox chkOfficeActive;
        private System.Windows.Forms.Button btnOfficeAdd;
        private System.Windows.Forms.Button btnOfficeSave;
        private System.Windows.Forms.Button btnOfficeDelete;
    }
}
