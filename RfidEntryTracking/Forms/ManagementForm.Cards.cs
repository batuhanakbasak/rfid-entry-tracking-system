using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using RfidEntryTracking.Data;
using RfidEntryTracking.Services;

namespace RfidEntryTracking
{
    // "Kartlar" tab: list, add (scan or type), update, activate/deactivate and delete cards.
    // Built in code, same layout as the other tabs (grid left, details right).
    public partial class ManagementForm
    {
        private readonly CardRepository _cardRepository = new CardRepository();
        private readonly StaffRepository _cardStaffRepository = new StaffRepository();
        private readonly SerialDeviceService _serialDevice = SerialDeviceService.Instance;
        private readonly AppCoordinator _coordinator = AppCoordinator.Instance;

        private DataGridView dgvCards;
        private TextBox txtCardId;
        private ComboBox cmbCardStaff;
        private TextBox txtCardUid;
        private Button btnReadCard;
        private CheckBox chkCardActive;
        private Button btnCardAdd;
        private Button btnCardUpdate;
        private Button btnCardClear;
        private Button btnCardToggle;
        private Button btnCardDelete;
        private Label lblCardInfo;

        private void InitializeCardsTab()
        {
            var page = new TabPage("Kartlar") { UseVisualStyleBackColor = true };

            dgvCards = new DataGridView
            {
                Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
                RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            dgvCards.Columns.Add(new DataGridViewTextBoxColumn { Name = "colCardId", HeaderText = "Kart ID", DataPropertyName = "CardId", FillWeight = 40 });
            dgvCards.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Kart UID", DataPropertyName = "Uid", FillWeight = 90 });
            dgvCards.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Personel", DataPropertyName = "StaffName", FillWeight = 110 });
            dgvCards.Columns.Add(new DataGridViewTextBoxColumn { Name = "colCardStatus", HeaderText = "Durum", DataPropertyName = "StatusText", FillWeight = 50 });
            dgvCards.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Atanma", DataPropertyName = "AssignedAtLocal", FillWeight = 90 });

            var group = new GroupBox { Text = "Kart Bilgileri", Location = new Point(6, 12), Size = new Size(350, 330) };
            txtCardId = new TextBox { Location = new Point(80, 30), Width = 260, ReadOnly = true, TabStop = false };
            cmbCardStaff = new ComboBox
            {
                Location = new Point(80, 65), Width = 260, DropDownStyle = ComboBoxStyle.DropDownList,
                DisplayMember = "ComboText", ValueMember = "StaffId"
            };
            txtCardUid = new TextBox { Location = new Point(80, 100), Width = 170, MaxLength = 20, CharacterCasing = CharacterCasing.Upper };
            btnReadCard = new Button { Text = "Kart Oku", Location = new Point(258, 98), Width = 82 };
            chkCardActive = new CheckBox { Text = "Aktif", Location = new Point(80, 135), Checked = true, AutoSize = true };
            btnCardAdd = new Button { Text = "Ekle", Location = new Point(15, 175), Width = 100 };
            btnCardUpdate = new Button { Text = "Güncelle", Location = new Point(125, 175), Width = 100, Enabled = false };
            btnCardClear = new Button { Text = "Temizle", Location = new Point(235, 175), Width = 100 };
            btnCardToggle = new Button { Text = "Durum Değiştir", Location = new Point(15, 212), Width = 100, Enabled = false };
            btnCardDelete = new Button { Text = "Sil", Location = new Point(125, 212), Width = 100, Enabled = false };
            lblCardInfo = new Label { Location = new Point(15, 255), Size = new Size(325, 65), Text = "" };

            group.Controls.Add(new Label { Text = "Kart ID", Location = new Point(15, 34), AutoSize = true });
            group.Controls.Add(new Label { Text = "Personel", Location = new Point(15, 69), AutoSize = true });
            group.Controls.Add(new Label { Text = "Kart UID", Location = new Point(15, 104), AutoSize = true });
            group.Controls.AddRange(new Control[]
            {
                txtCardId, cmbCardStaff, txtCardUid, btnReadCard, chkCardActive, btnCardAdd,
                btnCardUpdate, btnCardClear, btnCardToggle, btnCardDelete, lblCardInfo
            });
            var side = new Panel { Dock = DockStyle.Right, Width = 362 };
            side.Controls.Add(group);

            page.Controls.Add(dgvCards); // Fill first, edge panel after
            page.Controls.Add(side);
            tabManagement.TabPages.Add(page);

            dgvCards.SelectionChanged += dgvCards_SelectionChanged;
            dgvCards.CellFormatting += dgvCards_CellFormatting;
            btnReadCard.Click += btnReadCard_Click;
            btnCardAdd.Click += btnCardAdd_Click;
            btnCardUpdate.Click += btnCardUpdate_Click;
            btnCardClear.Click += (s, e) => ClearCardFields("");
            btnCardToggle.Click += btnCardToggle_Click;
            btnCardDelete.Click += btnCardDelete_Click;
            tabManagement.SelectedIndexChanged += (s, e) =>
            {
                if (tabManagement.SelectedTab == page) { LoadCards(null); }
            };

            _coordinator.EnrollmentCardRead += Coordinator_EnrollmentCardRead;
            FormClosed += (s, e) =>
            {
                _coordinator.EnrollmentCardRead -= Coordinator_EnrollmentCardRead;
                _coordinator.EndEnrollment();
            };
            UpdateCardButtons();
        }

        // Reloads staff + cards, then re-selects the given card (or leaves nothing selected).
        private void LoadCards(int? cardIdToSelect)
        {
            try
            {
                var staff = _cardStaffRepository.GetAll();
                var previous = cmbCardStaff.SelectedValue;
                cmbCardStaff.DataSource = staff;
                if (previous != null) { cmbCardStaff.SelectedValue = previous; }
                dgvCards.DataSource = _cardRepository.GetAll();
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                ShowError("Kartlar yüklenemedi.\n\n" + ex.Message);
                return;
            }

            dgvCards.ClearSelection();
            dgvCards.CurrentCell = null;
            if (cardIdToSelect != null)
            {
                foreach (DataGridViewRow row in dgvCards.Rows)
                {
                    if (((CardRecord)row.DataBoundItem).CardId == cardIdToSelect.Value)
                    {
                        dgvCards.CurrentCell = row.Cells[1];
                        row.Selected = true;
                        break;
                    }
                }
            }
            if (cardIdToSelect == null) { FillCardFields(null); }
            UpdateCardButtons();
        }

        private CardRecord GetSelectedCard()
        {
            return dgvCards.SelectedRows.Count == 0 ? null : (CardRecord)dgvCards.SelectedRows[0].DataBoundItem;
        }

        private void dgvCards_SelectionChanged(object sender, EventArgs e)
        {
            var card = GetSelectedCard();
            if (card != null) { FillCardFields(card); }
            UpdateCardButtons();
        }

        private void FillCardFields(CardRecord card)
        {
            txtCardId.Text = card == null ? "" : card.CardId.ToString();
            txtCardUid.Text = card == null ? "" : card.Uid;
            chkCardActive.Checked = card == null || card.Status == "active";
            if (card != null) { cmbCardStaff.SelectedValue = card.StaffId; }
        }

        // ID filled = editing an existing card (Update); empty = new card (Add).
        private void UpdateCardButtons()
        {
            var hasId = txtCardId.Text.Length > 0;
            btnCardAdd.Enabled = !hasId;
            btnCardUpdate.Enabled = hasId;
            btnCardToggle.Enabled = hasId;
            btnCardDelete.Enabled = hasId;
        }

        private void ClearCardFields(string message)
        {
            _coordinator.EndEnrollment();
            dgvCards.ClearSelection();
            dgvCards.CurrentCell = null;
            FillCardFields(null);
            lblCardInfo.Text = message;
            UpdateCardButtons();
        }

        private void dgvCards_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex == dgvCards.Columns["colCardStatus"].Index && e.Value != null)
            {
                var active = (string)e.Value == "Aktif";
                e.CellStyle.ForeColor = active ? Color.ForestGreen : Color.Firebrick;
                e.CellStyle.Font = new Font(dgvCards.Font, FontStyle.Bold);
            }
        }

        // Validates the fields; says why in the info label when invalid.
        private bool ReadCardFields(out string uid, out int staffId)
        {
            uid = SerialMessageParser.NormalizeUid(txtCardUid.Text);
            staffId = 0;
            if (!SerialMessageParser.IsValidUid(uid))
            {
                lblCardInfo.Text = "UID 8, 14 veya 20 karakterlik HEX olmalı (örn. A3617F0D).";
                return false;
            }
            if (cmbCardStaff.SelectedValue == null)
            {
                lblCardInfo.Text = "Personel seçin.";
                return false;
            }
            staffId = (int)cmbCardStaff.SelectedValue;
            return true;
        }

        private static bool IsDuplicate(SqlException ex)
        {
            return ex.Number == SqlErrorUniqueConstraint || ex.Number == SqlErrorUniqueIndex;
        }

        private void btnReadCard_Click(object sender, EventArgs e)
        {
            if (!_serialDevice.IsConnected)
            {
                lblCardInfo.Text = "Cihaz bağlı değil. Önce Dashboard'dan bağlanın.";
                return;
            }

            _coordinator.BeginEnrollment();
            lblCardInfo.Text = "Kartı okutun...";
        }

        private void Coordinator_EnrollmentCardRead(object sender, string uid)
        {
            if (IsDisposed || !IsHandleCreated) { return; }
            try
            {
                BeginInvoke(new Action(() =>
                {
                    txtCardUid.Text = uid; // only fills the box; nothing is saved yet
                    lblCardInfo.Text = "Kart okundu. Ekle veya Güncelle'ye basın.";
                }));
            }
            catch (InvalidOperationException) { }
        }

        private void btnCardAdd_Click(object sender, EventArgs e)
        {
            string uid; int staffId;
            if (!ReadCardFields(out uid, out staffId)) { return; }
            var staff = (StaffRecord)cmbCardStaff.SelectedItem;
            if (staff.Status != "active")
            {
                lblCardInfo.Text = "Pasif personele kart eklenemez.";
                return;
            }

            try
            {
                _cardRepository.Insert(uid, staffId);
                if (!chkCardActive.Checked) { MarkNewCardInactive(uid); }
            }
            catch (SqlException ex) when (IsDuplicate(ex))
            {
                lblCardInfo.Text = "Bu kart zaten kayıtlı.";
                return;
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                lblCardInfo.Text = "Eklenemedi: " + ex.Message;
                return;
            }

            _serialDevice.SendCommand(SerialMessageParser.CardSaved); // only after SQL succeeded
            _coordinator.EndEnrollment();
            LoadCards(null);
            lblCardInfo.Text = "Kart eklendi: " + uid;
        }

        private void MarkNewCardInactive(string uid)
        {
            foreach (var card in _cardRepository.GetAll())
            {
                if (card.Uid == uid) { _cardRepository.SetStatus(card.CardId, false); return; }
            }
        }

        private void btnCardUpdate_Click(object sender, EventArgs e)
        {
            var card = GetSelectedCard();
            string uid; int staffId;
            if (card == null || !ReadCardFields(out uid, out staffId)) { return; }

            try
            {
                _cardRepository.Update(card.CardId, uid, staffId, chkCardActive.Checked);
            }
            catch (SqlException ex) when (IsDuplicate(ex))
            {
                lblCardInfo.Text = "Bu UID başka bir kartta kayıtlı.";
                return;
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                lblCardInfo.Text = "Güncellenemedi: " + ex.Message;
                return;
            }

            _coordinator.EndEnrollment();
            LoadCards(card.CardId);
            lblCardInfo.Text = "Kart güncellendi: " + uid;
        }

        private void btnCardToggle_Click(object sender, EventArgs e)
        {
            var card = GetSelectedCard();
            if (card == null) { return; }
            var makeActive = card.Status != "active";
            try
            {
                _cardRepository.SetStatus(card.CardId, makeActive);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                lblCardInfo.Text = "Durum değiştirilemedi: " + ex.Message;
                return;
            }
            LoadCards(card.CardId);
            lblCardInfo.Text = "Kart " + (makeActive ? "aktif" : "pasif") + " yapıldı: " + card.Uid;
        }

        private void btnCardDelete_Click(object sender, EventArgs e)
        {
            var card = GetSelectedCard();
            if (card == null) { return; }
            if (MessageBox.Show(this, card.Uid + " kartı silinsin mi?", "Kart sil",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) { return; }
            try
            {
                _cardRepository.Delete(card.CardId);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                lblCardInfo.Text = "Silinemedi: " + ex.Message;
                return;
            }
            LoadCards(null);
            lblCardInfo.Text = "Kart silindi: " + card.Uid;
        }
    }
}
