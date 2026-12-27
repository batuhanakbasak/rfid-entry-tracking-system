using System;
using System.Drawing;
using System.Windows.Forms;
using RfidEntryTracking.Data;
using RfidEntryTracking.Services;

namespace RfidEntryTracking
{
    // "Cards" tab: list, add (scan or type), update, activate/deactivate and delete cards.
    // Built in code with the shared helpers in ManagementForm.cs (same layout as the staff tab).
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
        private CheckBox chkCardActive;
        private Button btnCardAdd;
        private Button btnCardUpdate;
        private Button btnCardToggle;
        private Button btnCardDelete;
        private Label lblCardInfo;

        private void InitializeCardsTab()
        {
            dgvCards = CreateGrid();
            AddColumn(dgvCards, "Card ID", "CardId", 40);
            AddColumn(dgvCards, "Card UID", "Uid", 90);
            AddColumn(dgvCards, "Staff", "StaffName", 110);
            AddColumn(dgvCards, "Status", "StatusText", 50, "colCardStatus");
            AddColumn(dgvCards, "Assigned", "AssignedAtLocal", 90);

            var group = CreateGroup("Card Details");
            txtCardId = new TextBox { Location = new Point(80, 30), Width = 260, ReadOnly = true, TabStop = false };
            cmbCardStaff = new ComboBox
            {
                Location = new Point(80, 65), Width = 260, DropDownStyle = ComboBoxStyle.DropDownList,
                DisplayMember = "ComboText", ValueMember = "StaffId"
            };
            txtCardUid = new TextBox { Location = new Point(80, 100), Width = 170, MaxLength = 20, CharacterCasing = CharacterCasing.Upper };
            var btnReadCard = new Button { Text = "Read Card", Location = new Point(258, 98), Width = 82 };
            chkCardActive = new CheckBox { Text = "Active", Location = new Point(80, 135), Checked = true, AutoSize = true };
            btnCardAdd = CreateButton("Add", 15, 175);
            btnCardUpdate = CreateButton("Update", 125, 175, false);
            var btnCardClear = CreateButton("Clear", 235, 175);
            btnCardToggle = CreateButton("Toggle Status", 15, 212, false);
            btnCardDelete = CreateButton("Delete", 125, 212, false);
            lblCardInfo = new Label { Location = new Point(15, 255), Size = new Size(325, 65) };

            AddLabel(group, "Card ID", 34);
            AddLabel(group, "Staff", 69);
            AddLabel(group, "Card UID", 104);
            group.Controls.AddRange(new Control[]
            {
                txtCardId, cmbCardStaff, txtCardUid, btnReadCard, chkCardActive, btnCardAdd,
                btnCardUpdate, btnCardClear, btnCardToggle, btnCardDelete, lblCardInfo
            });
            var page = AddTab("Cards", dgvCards, group);

            dgvCards.SelectionChanged += dgvCards_SelectionChanged;
            dgvCards.CellFormatting += (s, e) => ColorStatusCell(dgvCards, "colCardStatus", e);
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
            _coordinator.EnrollmentTimedOut += Coordinator_EnrollmentTimedOut;
            FormClosed += (s, e) =>
            {
                _coordinator.EnrollmentCardRead -= Coordinator_EnrollmentCardRead;
                _coordinator.EnrollmentTimedOut -= Coordinator_EnrollmentTimedOut;
                _coordinator.EndEnrollment();
            };
            UpdateCardButtons();
        }

        // Reloads staff + cards, then re-selects the given card (or leaves nothing selected).
        private void LoadCards(int? cardIdToSelect)
        {
            var error = RunDb(() =>
            {
                var previous = cmbCardStaff.SelectedValue;
                cmbCardStaff.DataSource = _cardStaffRepository.GetAll();
                if (previous != null) { cmbCardStaff.SelectedValue = previous; }
                dgvCards.DataSource = _cardRepository.GetAll();
            }, "Could not load cards.\n\n");
            if (error != null)
            {
                ShowError(error);
                return;
            }

            ClearGridSelection(dgvCards);
            if (cardIdToSelect != null)
            {
                SelectRow<CardRecord>(dgvCards, c => c.CardId == cardIdToSelect.Value);
            }
            else
            {
                FillCardFields(null);
            }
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
            chkCardActive.Checked = card == null || card.Status == RecordStatus.Active;
            if (card != null) { cmbCardStaff.SelectedValue = card.StaffId; }
        }

        // ID filled = editing an existing card (Update); empty = new card (Add).
        private void UpdateCardButtons()
        {
            SetEditMode(txtCardId.Text.Length > 0, btnCardAdd, btnCardUpdate, btnCardToggle, btnCardDelete);
        }

        private void ClearCardFields(string message)
        {
            _coordinator.EndEnrollment();
            ClearGridSelection(dgvCards);
            FillCardFields(null);
            lblCardInfo.Text = message;
            UpdateCardButtons();
        }

        // Validates the fields; says why in the info label when invalid.
        private bool ReadCardFields(out string uid, out int staffId)
        {
            uid = SerialMessageParser.NormalizeUid(txtCardUid.Text);
            staffId = 0;
            if (!SerialMessageParser.IsValidUid(uid))
            {
                lblCardInfo.Text = "UID must be 8, 14 or 20 HEX characters (e.g. A3617F0D).";
                return false;
            }
            if (cmbCardStaff.SelectedValue == null)
            {
                lblCardInfo.Text = "Select a staff member.";
                return false;
            }
            staffId = (int)cmbCardStaff.SelectedValue;
            return true;
        }

        private void btnReadCard_Click(object sender, EventArgs e)
        {
            if (!_serialDevice.IsConnected)
            {
                lblCardInfo.Text = "Device not connected. Connect from the Dashboard first.";
                return;
            }

            _coordinator.BeginEnrollment();
            lblCardInfo.Text = "Scan the card... (waiting up to " + (AppCoordinator.DefaultEnrollmentTimeoutMs / 1000) + " seconds)";
        }

        private void Coordinator_EnrollmentCardRead(object sender, string uid)
        {
            if (IsDisposed || !IsHandleCreated) { return; }
            try
            {
                BeginInvoke(new Action(() =>
                {
                    txtCardUid.Text = uid; // only fills the box; nothing is saved yet
                    lblCardInfo.Text = "Card read. Press Add or Update (a second card is ignored until you press Read Card again).";
                }));
            }
            catch (InvalidOperationException) { }
        }

        private void Coordinator_EnrollmentTimedOut(object sender, EventArgs e)
        {
            if (IsDisposed || !IsHandleCreated) { return; }
            try
            {
                BeginInvoke(new Action(() => lblCardInfo.Text = "No card was read. Press Read Card to try again."));
            }
            catch (InvalidOperationException) { }
        }

        private void btnCardAdd_Click(object sender, EventArgs e)
        {
            string uid; int staffId;
            if (!ReadCardFields(out uid, out staffId)) { return; }
            if (((StaffRecord)cmbCardStaff.SelectedItem).Status != RecordStatus.Active)
            {
                lblCardInfo.Text = "Cannot add a card to an inactive staff member.";
                return;
            }

            var error = RunDb(() => _cardRepository.Insert(uid, staffId, chkCardActive.Checked), "Could not add: ",
                IsDuplicate, "This card is already registered.");
            if (error != null) { lblCardInfo.Text = error; return; }

            _serialDevice.SendCommand(SerialMessageParser.CardSaved); // only after SQL succeeded
            _coordinator.EndEnrollment();
            LoadCards(null);
            lblCardInfo.Text = "Card added: " + uid;
        }

        private void btnCardUpdate_Click(object sender, EventArgs e)
        {
            var card = GetSelectedCard();
            string uid; int staffId;
            if (card == null || !ReadCardFields(out uid, out staffId)) { return; }

            var error = RunDb(() => _cardRepository.Update(card.CardId, uid, staffId, chkCardActive.Checked), "Could not update: ",
                IsDuplicate, "This UID belongs to another card.");
            if (error != null) { lblCardInfo.Text = error; return; }

            _coordinator.EndEnrollment();
            LoadCards(card.CardId);
            lblCardInfo.Text = "Card updated: " + uid;
        }

        private void btnCardToggle_Click(object sender, EventArgs e)
        {
            var card = GetSelectedCard();
            if (card == null) { return; }

            var makeActive = card.Status != RecordStatus.Active;
            var error = RunDb(() => _cardRepository.SetStatus(card.CardId, makeActive), "Could not change status: ");
            if (error != null) { lblCardInfo.Text = error; return; }

            LoadCards(card.CardId);
            lblCardInfo.Text = "Card set to " + (makeActive ? "active" : "inactive") + ": " + card.Uid;
        }

        private void btnCardDelete_Click(object sender, EventArgs e)
        {
            var card = GetSelectedCard();
            if (card == null || !ConfirmDelete("Delete card " + card.Uid + "?", "Delete card")) { return; }

            var error = RunDb(() => _cardRepository.Delete(card.CardId), "Could not delete: ");
            if (error != null) { lblCardInfo.Text = error; return; }

            LoadCards(null);
            lblCardInfo.Text = "Card deleted: " + card.Uid;
        }
    }
}
