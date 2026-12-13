using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DropResize
{
    public partial class Form1 : Form
    {
        private readonly ProfileStore profileStore = new ProfileStore();
        private readonly UpdateCheckService updateCheckService = new UpdateCheckService();
        private readonly AutoUpdateService autoUpdateService = new AutoUpdateService();
        private readonly HashSet<ImageCardControl> selectedCards = new HashSet<ImageCardControl>();
        private readonly ConcurrentQueue<ResizeResult> pendingResults = new ConcurrentQueue<ResizeResult>();

        private List<ResizeProfile> profiles;
        private CancellationTokenSource currentCancellation;
        private CancellationTokenSource updateCheckCancellation;
        private Task currentProcessingTask;
        private bool isProcessing;
        private bool updateCheckInProgress;
        private bool changelogRequested;
        private UpdateInfo availableUpdate;
        private bool suppressUpdateCheckSettingSave;
        private TempBatchManager currentBatchFolder;
        private int currentBatchId;
        private ImageCardControl dragStartCard;
        private ImageCardControl focusedCard;
        private ImageCardControl selectionAnchorCard;
        private Point dragStartPoint;
        private bool marqueeSelecting;
        private bool marqueeAdditive;
        private Point marqueeStartContentPoint;
        private Point lastMarqueeMousePoint;
        private int completedImageCount;
        private int totalImageCount;
        private int progressBatchId;
        private readonly object progressLock = new object();

        public Form1()
        {
            InitializeComponent();
            profiles = profileStore.Load();
            ConfigureRuntimeUi();
            RestoreWindowSettings();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            if (checkUpdatesCheckBox.Checked)
            {
                BeginUpdateCheck();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SaveWindowSettings();

            if (isProcessing && currentCancellation != null)
            {
                CancelCurrentBatch();
            }

            if (updateCheckCancellation != null)
            {
                updateCheckCancellation.Cancel();
            }

            DeleteCurrentBatchFolder();
            TempBatchManager.DeleteRoot();

            base.OnFormClosing(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (MoveFocusedCard(keyData))
            {
                return true;
            }

            var activeCard = ActiveControl as ImageCardControl;
            if (keyData == Keys.Enter && activeCard != null && activeCard.Parent == cardsPanel)
            {
                SetFocusedCard(activeCard, false);
                OpenResultFile(activeCard);
                return true;
            }

            if (keyData == Keys.Delete && RemoveSelectedCards())
            {
                return true;
            }

            if (keyData == (Keys.Control | Keys.A))
            {
                SelectAllResultCards();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void RestoreWindowSettings()
        {
            var settings = Properties.Settings.Default;

            if (settings.WindowSize.Width >= MinimumSize.Width && settings.WindowSize.Height >= MinimumSize.Height)
            {
                StartPosition = FormStartPosition.Manual;
                Size = settings.WindowSize;

                var restoredBounds = new Rectangle(settings.WindowLocation, settings.WindowSize);
                if (Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(restoredBounds)))
                {
                    Location = settings.WindowLocation;
                }
            }

            if (settings.WindowState == FormWindowState.Maximized)
            {
                WindowState = FormWindowState.Maximized;
            }
        }

        private void SaveWindowSettings()
        {
            var settings = Properties.Settings.Default;
            var bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;

            if (bounds.Width >= MinimumSize.Width && bounds.Height >= MinimumSize.Height)
            {
                settings.WindowLocation = bounds.Location;
                settings.WindowSize = bounds.Size;
            }

            settings.WindowState = WindowState == FormWindowState.Minimized
                ? FormWindowState.Normal
                : WindowState;
            settings.Save();
        }

        private void ConfigureRuntimeUi()
        {
            Text = "Drop&Resize " + GetCurrentVersionText();
            statusLabel.UseMnemonic = false;
            statusLabel.Links.Clear();
            statusLabel.LinkClicked += ShowChangelog;
            var changelog = new LinkLabel { AutoSize = true, Text = UiText.Changelog };
            changelog.LinkClicked += ShowChangelog;
            changelog.TabIndex = checkUpdatesCheckBox.TabIndex + 1;
            sidebarPanel.Controls.Add(changelog, 0, 13);
            if (UiText.Russian)
            {
                profileCaptionLabel.Text = "Профиль";
                addProfileButton.Text = "Добавить";
                editProfileButton.Text = "Изменить";
                deleteProfileButton.Text = "Удалить";
                resetProfileButton.Text = "Сбросить";
                workersCaptionLabel.Text = "Число процессов";
                resizeAgainButton.Text = "Обработать снова";
                checkUpdatesCheckBox.Text = "Проверять обновления";
                instructionLabel.Text = "Перетащите изображения сюда.\n" +
                    "Чтобы сохранить результат, перетащите карточки в папку.\n\n" +
                    "Ctrl + щелчок — выбрать отдельные карточки. Ctrl+A — выбрать все готовые.\n" +
                    "Shift + щелчок или Shift + стрелки — выделить диапазон.\n" +
                    "Стрелки — перейти к другой карточке. Delete — убрать выбранные.\n" +
                    "Двойной щелчок или Enter — открыть готовый файл.";
                statusLabel.Text = "Готово";
                processingLabel.Text = "Обработка изображений…";
                profileComboBox.Format += (sender, e) =>
                {
                    if (e.ListItem is ResizeProfile profile) e.Value = UiText.ProfileName(profile);
                };
            }
            BindProfiles(profileStore.LoadLastProfileId());
            profileComboBox.SelectedIndexChanged += ProfileComboBox_SelectedIndexChanged;

            workerComboBox.Items.Clear();
            workerComboBox.Items.AddRange(new object[] { UiText.Automatic, "1", "2", "4", "8", "16", UiText.Manual });
            workerComboBox.SelectedIndex = 0;
            customWorkerCount.Maximum = Math.Max(1, Math.Min(WorkerProcessPool.MaximumWorkerCount, Environment.ProcessorCount * 2));
            customWorkerCount.Value = Math.Min(customWorkerCount.Maximum, Math.Max(1, Environment.ProcessorCount));
            customWorkerCount.Enabled = false;

            suppressUpdateCheckSettingSave = true;
            checkUpdatesCheckBox.Checked = Properties.Settings.Default.CheckForUpdates;
            suppressUpdateCheckSettingSave = false;

            processingOverlay.BackColor = Color.FromArgb(235, 255, 255, 255);
            processingOverlay.BringToFront();
            CenterProcessingBox();
            UpdateInstructionLayout();
        }

        private static string GetCurrentVersionText()
        {
            var location = Assembly.GetExecutingAssembly().Location;
            var fileVersion = FileVersionInfo.GetVersionInfo(location).FileVersion;

            return string.IsNullOrWhiteSpace(fileVersion)
                ? Assembly.GetExecutingAssembly().GetName().Version.ToString()
                : fileVersion;
        }

        private void BindProfiles(string selectedId)
        {
            var id = selectedId;
            if (id == null && profileComboBox != null && profileComboBox.SelectedItem is ResizeProfile)
            {
                id = ((ResizeProfile)profileComboBox.SelectedItem).Id;
            }

            profileComboBox.DataSource = null;
            profileComboBox.DataSource = profiles;

            if (!string.IsNullOrEmpty(id))
            {
                var selected = profiles.FirstOrDefault(p => p.Id == id);
                if (selected != null)
                {
                    profileComboBox.SelectedItem = selected;
                }
            }
        }

        private void AddProfile_Click(object sender, EventArgs e)
        {
            var baseProfile = ((ResizeProfile)profileComboBox.SelectedItem).Clone();
            baseProfile.Id = Guid.NewGuid().ToString("N");
            baseProfile.Name = UiText.CustomProfile + baseProfile.MaxWidth;
            baseProfile.IsBuiltIn = false;

            using (var dialog = new ProfileEditorDialog(baseProfile))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                profiles.Add(dialog.Profile);
                profileStore.Save(profiles);
                BindProfiles(dialog.Profile.Id);
            }
        }

        private void EditProfile_Click(object sender, EventArgs e)
        {
            var selected = profileComboBox.SelectedItem as ResizeProfile;
            if (selected == null)
            {
                return;
            }

            using (var dialog = new ProfileEditorDialog(selected))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                var index = profiles.FindIndex(p => p.Id == selected.Id);
                profiles[index] = dialog.Profile;
                profileStore.Save(profiles);
                BindProfiles(dialog.Profile.Id);
            }
        }

        private void DeleteProfile_Click(object sender, EventArgs e)
        {
            var selected = profileComboBox.SelectedItem as ResizeProfile;
            if (selected == null)
            {
                return;
            }

            if (selected.IsBuiltIn)
            {
                MessageBox.Show(
                    UiText.BuiltInProtected,
                    "Drop&Resize",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            var answer = MessageBox.Show(
                UiText.DeleteProfile,
                "Drop&Resize",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (answer != DialogResult.Yes)
            {
                return;
            }

            profiles.Remove(selected);
            profileStore.Save(profiles);
            BindProfiles(profiles.FirstOrDefault() == null ? null : profiles.First().Id);
        }

        private void ResetProfile_Click(object sender, EventArgs e)
        {
            var selected = profileComboBox.SelectedItem as ResizeProfile;
            if (selected == null)
            {
                return;
            }

            if (!selected.IsBuiltIn)
            {
                MessageBox.Show(
                    UiText.OnlyBuiltIn,
                    "Drop&Resize",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            var defaultProfile = profileStore.GetDefaultBuiltIn(selected.Id);
            if (defaultProfile == null)
            {
                return;
            }

            var index = profiles.FindIndex(p => p.Id == selected.Id);
            profiles[index] = defaultProfile;
            profileStore.Save(profiles);
            BindProfiles(defaultProfile.Id);
        }

        private void WorkerComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            customWorkerCount.Enabled = IsCustomWorkerCount;
        }

        private void CheckUpdatesCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            if (suppressUpdateCheckSettingSave)
            {
                return;
            }

            Properties.Settings.Default.CheckForUpdates = checkUpdatesCheckBox.Checked;
            Properties.Settings.Default.Save();

            if (checkUpdatesCheckBox.Checked)
            {
                BeginUpdateCheck();
            }
            else if (updateCheckCancellation != null)
            {
                updateCheckCancellation.Cancel();
            }
        }

        private void ProfileComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            var selected = profileComboBox.SelectedItem as ResizeProfile;
            if (selected != null)
            {
                profileStore.SaveLastProfileId(selected.Id);
            }
        }

        private void CardsPanel_Resize(object sender, EventArgs e)
        {
            UpdateInstructionLayout();
        }

        private void ProcessingOverlay_Resize(object sender, EventArgs e)
        {
            CenterProcessingBox();
        }

        private void CenterProcessingBox()
        {
            if (processingOverlay == null || processingBox == null)
            {
                return;
            }

            processingBox.Location = new Point(
                Math.Max(0, (processingOverlay.ClientSize.Width - processingBox.Width) / 2),
                Math.Max(0, (processingOverlay.ClientSize.Height - processingBox.Height) / 2));
        }

        private async void ResizeAgain_Click(object sender, EventArgs e)
        {
            var sourceCards = selectedCards.Count > 0
                ? (IEnumerable<ImageCardControl>)selectedCards
                : cardsPanel.Controls.OfType<ImageCardControl>().ToList();

            var inputFiles = sourceCards
                .Select(c => c.Result.InputPath)
                .Where(ImageResizeService.IsSupportedInputFile)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (inputFiles.Count == 0)
            {
                SetStatus(UiText.MissingSources);
                return;
            }

            await StartProcessingAsync(inputFiles);
        }

        private void ShowChangelog(object sender, LinkLabelLinkClickedEventArgs e)
        {
            changelogRequested = true;
            if (availableUpdate == null) SetStatus(UiText.Checking);
            BeginUpdateCheck();
        }

        private void BeginUpdateCheck()
        {
            if (updateCheckInProgress || (!changelogRequested && !checkUpdatesCheckBox.Checked))
            {
                return;
            }

            if (updateCheckCancellation != null)
            {
                updateCheckCancellation.Cancel();
            }

            updateCheckCancellation = new CancellationTokenSource();
            var ignored = CheckForUpdatesAsync(updateCheckCancellation.Token);
        }

        private async Task CheckForUpdatesAsync(CancellationToken cancellationToken)
        {
            updateCheckInProgress = true;

            try
            {
                var update = availableUpdate;
                string checkError = null;
                try
                {
                    if (update == null)
                        update = await updateCheckService.CheckForUpdateAsync(cancellationToken);
                }
                catch (Exception ex) when (changelogRequested && !cancellationToken.IsCancellationRequested)
                {
                    // Manual checks report network failures in the dialog as well.
                    checkError = UiText.UpdateFailed + ex.Message;
                }
                cancellationToken.ThrowIfCancellationRequested();
                if (update == null && !changelogRequested) return;
                availableUpdate = update;
                if (update == null) SetStatus(checkError ?? UiText.NoUpdate);
                else ShowUpdateStatus(update.VersionText);
                using (var dialog = new UpdateAvailableDialog(update, checkError))
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK && update != null)
                    {
                        availableUpdate = null;
                        await InstallUpdateAsync(update, cancellationToken);
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                if (!cancellationToken.IsCancellationRequested)
                {
                    SetStatus(UiText.UpdateFailed + ex.Message);
                }
            }
            finally
            {
                if (updateCheckCancellation != null && updateCheckCancellation.Token == cancellationToken)
                {
                    updateCheckCancellation.Dispose();
                    updateCheckCancellation = null;
                }

                changelogRequested = false;
                updateCheckInProgress = false;
            }
        }

        private async Task InstallUpdateAsync(UpdateInfo update, CancellationToken cancellationToken)
        {
            if (isProcessing)
            {
                var answer = MessageBox.Show(
                    UiText.CancelForUpdate,
                    "Drop&Resize",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (answer != DialogResult.Yes)
                {
                    return;
                }

                CancelCurrentBatch();
            }

            await autoUpdateService.DownloadAndStartUpdateAsync(
                update,
                SetStatusThreadSafe,
                cancellationToken);

            Application.Exit();
        }

        private void Form1_DragEnter(object sender, DragEventArgs e)
        {
            e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private async void Form1_DragDrop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                return;
            }

            var droppedFiles = ((string[])e.Data.GetData(DataFormats.FileDrop)).ToList();
            var files = droppedFiles
                .Where(ImageResizeService.IsSupportedInputFile)
                .Where(path => !IsInCurrentBatchFolder(path))
                .ToList();

            if (files.Count == 0)
            {
                SetStatus(droppedFiles.Any(IsInCurrentBatchFolder)
                    ? UiText.Ignored
                    : UiText.Unsupported);
                return;
            }

            await StartProcessingAsync(files);
        }

        private async Task StartProcessingAsync(List<string> files)
        {
            if (isProcessing)
            {
                var answer = MessageBox.Show(
                    UiText.CancelForBatch,
                    "Drop&Resize", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer != DialogResult.Yes) return;
            }

            var previousTask = currentProcessingTask;
            if (currentCancellation != null) currentCancellation.Cancel();
            var batchCancellation = new CancellationTokenSource();
            currentCancellation = batchCancellation;
            var batchId = ++currentBatchId;
            isProcessing = true;
            var profile = ((ResizeProfile)profileComboBox.SelectedItem).Clone();
            var workerCount = GetWorkerCount();
            var successCount = 0;
            var errorCount = 0;
            var finished = false;

            try
            {
                SetStatus(string.Format(UiText.Preparing, files.Count));
                ShowProcessingOverlay(files.Count, workerCount);
                // Cancellation must finish closing every old worker before deleting its output files.
                if (previousTask != null)
                {
                    try { await previousTask; }
                    catch { /* The previous batch reports its own failure. */ }
                }
                batchCancellation.Token.ThrowIfCancellationRequested();
                if (batchId != currentBatchId) return;

                await CleanupCurrentBatchFolderAsync();
                batchCancellation.Token.ThrowIfCancellationRequested();
                if (batchId != currentBatchId) return;
                currentBatchFolder = TempBatchManager.Create();
                SetStatus(string.Format(UiText.Processing, files.Count, workerCount));
                RecordBatchProgress(0, 0, batchId);
                resultFlushTimer.Start();
                await Task.Delay(20, batchCancellation.Token);

                var pool = new WorkerProcessPool(EmbeddedExecutableCache.GetExecutablePath("Drop&Resize.Worker.exe"));
                var processingTask = pool.ProcessAsync(files, profile, currentBatchFolder.BatchFolder, workerCount,
                    batchCancellation.Token,
                    result =>
                    {
                        if (result.Success) Interlocked.Increment(ref successCount);
                        else Interlocked.Increment(ref errorCount);
                        QueueResult(result, batchId);
                    },
                    (done, total) => RecordBatchProgress(done, total, batchId));
                currentProcessingTask = processingTask;
                await processingTask;

                while (!pendingResults.IsEmpty)
                {
                    batchCancellation.Token.ThrowIfCancellationRequested();
                    FlushPendingResults(12);
                    await Task.Yield();
                }
                finished = true;
            }
            catch (OperationCanceledException)
            {
                SetStatusSafe(UiText.Canceled, batchId);
            }
            catch (Exception ex)
            {
                SetStatusSafe(UiText.Failed + ex.Message, batchId);
            }
            finally
            {
                if (currentCancellation == batchCancellation)
                {
                    currentProcessingTask = null;
                    currentCancellation = null;
                    RecordBatchProgress(0, 0, batchId);
                    FlushPendingResults(int.MaxValue);
                    resultFlushTimer.Stop();
                    HideProcessingOverlay();
                    isProcessing = false;
                    if (finished)
                    {
                        SetStatusSafe(string.Format(UiText.Complete, successCount, errorCount), batchId);
                    }
                }
                batchCancellation.Dispose();
            }
        }

        private void CancelCurrentBatch()
        {
            if (currentCancellation != null) currentCancellation.Cancel();
        }

        private bool IsInCurrentBatchFolder(string path)
        {
            if (currentBatchFolder == null || string.IsNullOrEmpty(currentBatchFolder.BatchFolder))
            {
                return false;
            }

            var folder =
                Path.GetFullPath(currentBatchFolder.BatchFolder)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) +
                Path.DirectorySeparatorChar;

            var fullPath = Path.GetFullPath(path);
            return fullPath.StartsWith(folder, StringComparison.OrdinalIgnoreCase);
        }

        private bool IsCustomWorkerCount => workerComboBox.SelectedIndex == workerComboBox.Items.Count - 1;

        private int GetWorkerCount()
        {
            if (workerComboBox.SelectedIndex == 0)
            {
                return WorkerProcessPool.GetAutomaticWorkerCount();
            }

            if (IsCustomWorkerCount)
            {
                return (int)customWorkerCount.Value;
            }

            return int.Parse(workerComboBox.SelectedItem.ToString());
        }

        private void ClearCurrentBatch()
        {
            ResizeResult ignored;
            while (pendingResults.TryDequeue(out ignored))
            {
                ignored.Dispose();
            }

            ResetCardInteraction();
            RemoveCards(new HashSet<ImageCardControl>(GetResultCards()));
        }

        private async Task CleanupCurrentBatchFolderAsync()
        {
            ClearCurrentBatch();
            var previousBatchFolder = currentBatchFolder;
            currentBatchFolder = null;
            // File deletion can be slow on antivirus-scanned or busy disks; leave the UI responsive.
            if (previousBatchFolder != null) await Task.Run(() => previousBatchFolder.Delete());
        }

        private void DeleteCurrentBatchFolder()
        {
            if (currentBatchFolder != null)
            {
                currentBatchFolder.Delete();
                currentBatchFolder = null;
            }
        }

        private void QueueResult(ResizeResult result, int batchId)
        {
            if (batchId != currentBatchId)
            {
                result.Dispose();
                return;
            }

            pendingResults.Enqueue(result);
        }

        private void RecordBatchProgress(int completedImages, int totalImages, int batchId)
        {
            lock (progressLock)
            {
                if (batchId != currentBatchId) return;
                completedImageCount = completedImages;
                totalImageCount = totalImages;
                progressBatchId = batchId;
            }
        }

        private void ResultFlushTimer_Tick(object sender, EventArgs e)
        {
            // One UI timer coalesces progress and result cards; workers never post per-file UI messages.
            lock (progressLock)
            {
                if (progressBatchId == currentBatchId && totalImageCount > 0)
                {
                    SetStatus(string.Format(UiText.Processed, completedImageCount, totalImageCount));
                    UpdateProcessingOverlay(completedImageCount, totalImageCount);
                }
            }
            FlushPendingResults(12);
        }

        private void FlushPendingResults(int maxCount)
        {
            var added = 0;
            ResizeResult result;
            cardsPanel.SuspendLayout();
            while (added < maxCount && pendingResults.TryDequeue(out result))
            {
                AddResultCard(result);
                added++;
            }
            cardsPanel.ResumeLayout();
        }

        private void AddResultCard(ResizeResult result)
        {
            if (instructionLabel.Parent == cardsPanel)
            {
                cardsPanel.Controls.Remove(instructionLabel);
            }

            var card = new ImageCardControl(result);
            card.CardMouseDown += ImageCard_MouseDown;
            card.CardMouseMove += ImageCard_MouseMove;
            card.CardMouseUp += ImageCard_MouseUp;
            card.CardMouseDoubleClick += ImageCard_MouseDoubleClick;
            card.SetDropHandlers(Form1_DragEnter, Form1_DragDrop);
            cardsPanel.Controls.Add(card);
        }

        private void CardsPanel_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || instructionLabel.Parent == cardsPanel)
            {
                return;
            }

            marqueeSelecting = true;
            marqueeAdditive = (ModifierKeys & Keys.Control) == Keys.Control;
            marqueeStartContentPoint = ToContentPoint(e.Location);
            lastMarqueeMousePoint = e.Location;
            cardsPanel.SelectionRectangle = Rectangle.Empty;
            cardsPanel.Capture = true;
            marqueeScrollTimer.Start();

            if (!marqueeAdditive)
            {
                ClearSelection();
                selectionAnchorCard = null;
            }
        }

        private void CardsPanel_MouseMove(object sender, MouseEventArgs e)
        {
            if (!marqueeSelecting)
            {
                return;
            }

            lastMarqueeMousePoint = e.Location;
            UpdateMarqueeSelection(e.Location);
        }

        private void CardsPanel_MouseUp(object sender, MouseEventArgs e)
        {
            if (!marqueeSelecting)
            {
                return;
            }

            marqueeSelecting = false;
            cardsPanel.Capture = false;
            marqueeScrollTimer.Stop();
            cardsPanel.SelectionRectangle = Rectangle.Empty;
        }

        private void MarqueeScrollTimer_Tick(object sender, EventArgs e)
        {
            if (!marqueeSelecting)
            {
                marqueeScrollTimer.Stop();
                return;
            }

            var scrolled = ScrollForMarqueePoint(lastMarqueeMousePoint);
            if (scrolled)
            {
                UpdateMarqueeSelection(lastMarqueeMousePoint);
            }
        }

        private bool ScrollForMarqueePoint(Point point)
        {
            const int edge = 28;
            const int step = 24;

            var currentY = -cardsPanel.AutoScrollPosition.Y;
            var nextY = currentY;

            if (point.Y < 0)
            {
                nextY = Math.Max(0, currentY - step);
            }
            else if (point.Y > cardsPanel.ClientSize.Height)
            {
                nextY = Math.Min(cardsPanel.VerticalScroll.Maximum, currentY + step);
            }
            else if (point.Y < edge)
            {
                nextY = Math.Max(0, currentY - step);
            }
            else if (point.Y > cardsPanel.ClientSize.Height - edge)
            {
                nextY = Math.Min(cardsPanel.VerticalScroll.Maximum, currentY + step);
            }

            if (nextY == currentY)
            {
                return false;
            }

            cardsPanel.AutoScrollPosition = new Point(-cardsPanel.AutoScrollPosition.X, nextY);
            return true;
        }

        private void UpdateMarqueeSelection(Point mousePoint)
        {
            var currentContentPoint = ToContentPoint(mousePoint);
            var contentRectangle = MakeRectangle(marqueeStartContentPoint, currentContentPoint);
            var clientRectangle = ContentToClientRectangle(contentRectangle);
            cardsPanel.SelectionRectangle = clientRectangle;
            ApplyMarqueeSelection(clientRectangle, marqueeAdditive);
        }

        private void ImageCard_MouseDown(object sender, MouseEventArgs e)
        {
            var card = (ImageCardControl)sender;
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            if (e.Clicks > 1)
            {
                dragStartCard = null;
                return;
            }

            SelectCard(card, ModifierKeys);
            dragStartCard = card.Result.Success ? card : null;
            dragStartPoint = e.Location;
        }

        private void SelectCard(ImageCardControl card, Keys modifiers)
        {
            if ((modifiers & Keys.Shift) != 0)
            {
                SelectRangeTo(card, (modifiers & Keys.Control) != 0);
                return;
            }

            selectionAnchorCard = card;
            SetFocusedCard(card, !card.Result.Success);
            if (!card.Result.Success) return;

            if ((modifiers & Keys.Control) != 0)
            {
                ToggleCardSelection(card);
            }
            else if (!selectedCards.Contains(card))
            {
                SelectOnly(card);
            }
        }

        private void SelectRangeTo(ImageCardControl targetCard, bool additive)
        {
            var cards = GetResultCards();
            var targetIndex = cards.IndexOf(targetCard);
            if (targetIndex < 0) return;

            if (selectionAnchorCard == null || selectionAnchorCard.Parent != cardsPanel)
            {
                selectionAnchorCard = focusedCard != null && focusedCard.Parent == cardsPanel
                    ? focusedCard : targetCard;
            }

            // Keep the anchor fixed while Shift moves the other end, including back across it.
            var anchorIndex = cards.IndexOf(selectionAnchorCard);
            var firstIndex = Math.Min(anchorIndex, targetIndex);
            var lastIndex = Math.Max(anchorIndex, targetIndex);
            for (var index = 0; index < cards.Count; index++)
            {
                var inRange = index >= firstIndex && index <= lastIndex;
                if (!additive || inRange)
                    SetCardSelected(cards[index], inRange && cards[index].Result.Success);
            }

            SetFocusedCard(targetCard, false);
        }

        private void SetCardSelected(ImageCardControl card, bool selected)
        {
            if (selected) selectedCards.Add(card);
            else selectedCards.Remove(card);
            card.IsSelected = selected;
        }

        private void ImageCard_MouseMove(object sender, MouseEventArgs e)
        {
            if (dragStartCard == null || e.Button != MouseButtons.Left)
            {
                return;
            }

            if (Math.Abs(e.X - dragStartPoint.X) < SystemInformation.DragSize.Width / 2 &&
                Math.Abs(e.Y - dragStartPoint.Y) < SystemInformation.DragSize.Height / 2)
            {
                return;
            }

            var dragCard = dragStartCard;
            dragStartCard = null;

            if (!selectedCards.Contains(dragCard))
            {
                SelectOnly(dragCard);
            }

            DragSelectedCards();
        }

        private void ImageCard_MouseUp(object sender, MouseEventArgs e)
        {
            dragStartCard = null;
        }

        private void ImageCard_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            var card = (ImageCardControl)sender;
            dragStartCard = null;
            SetFocusedCard(card, false);
            OpenResultFile(card);
        }

        private void OpenResultFile(ImageCardControl card)
        {
            if (card.IsDisposed || card.Parent != cardsPanel || !card.Result.Success) return;
            var outputPath = card.Result.OutputPath;
            if (!File.Exists(outputPath))
            {
                SetStatus(UiText.MissingOutput + outputPath);
                return;
            }

            try
            {
                var fullPath = Path.GetFullPath(outputPath);
                OpenFileInDefaultApplication(new ProcessStartInfo
                {
                    FileName = fullPath,
                    WorkingDirectory = Path.GetDirectoryName(fullPath),
                    UseShellExecute = true,
                    Verb = "open"
                });
                SetStatus(UiText.Opened + Path.GetFileName(fullPath) + ".");
            }
            catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException ||
                ex is IOException || ex is UnauthorizedAccessException)
            {
                SetStatus(UiText.OpenFailed + ex.Message);
            }
        }

        protected virtual void OpenFileInDefaultApplication(ProcessStartInfo startInfo)
        {
            // The shell uses the user's file association; disposing this handle does not close the viewer.
            using (Process.Start(startInfo)) { }
        }

        private void SelectOnly(ImageCardControl card)
        {
            ClearSelection();
            SetCardSelected(card, card.Result.Success);
            selectionAnchorCard = card;
            SetFocusedCard(card, false);
        }

        private void ClearSelection()
        {
            foreach (var selected in selectedCards)
            {
                selected.IsSelected = false;
            }

            selectedCards.Clear();
        }

        private bool RemoveSelectedCards()
        {
            var allCards = GetResultCards();
            var cardsToRemove = new HashSet<ImageCardControl>(
                selectedCards.Where(card => card.Parent == cardsPanel));

            if (cardsToRemove.Count == 0 && focusedCard != null && focusedCard.Parent == cardsPanel)
            {
                cardsToRemove.Add(focusedCard);
            }

            if (cardsToRemove.Count == 0)
            {
                return false;
            }

            var focusIndex = GetReplacementFocusIndex(allCards, cardsToRemove);
            ResetCardInteraction();
            RemoveCards(cardsToRemove);

            var remainingCards = GetResultCards();
            if (remainingCards.Count > 0)
            {
                SetFocusedCard(remainingCards[Math.Min(focusIndex, remainingCards.Count - 1)], true);
            }

            return true;
        }

        private void ResetCardInteraction()
        {
            dragStartCard = null;
            selectionAnchorCard = null;
            marqueeSelecting = false;
            marqueeScrollTimer.Stop();
            cardsPanel.Capture = false;
            cardsPanel.SelectionRectangle = Rectangle.Empty;
            ClearFocusedCard();
            selectedCards.Clear();
        }

        private void RemoveCards(ISet<ImageCardControl> cardsToRemove)
        {
            var restoreVisibility = cardsPanel.Visible;
            var parent = cardsPanel.Parent;
            if (parent != null) parent.SuspendLayout();
            cardsPanel.SuspendLayout();
            try
            {
                // Suppress layout and native child-window redraws throughout the removal.
                if (restoreVisibility) cardsPanel.Hide();
                for (var index = cardsPanel.Controls.Count - 1; index >= 0; index--)
                {
                    var card = cardsPanel.Controls[index] as ImageCardControl;
                    if (card == null || !cardsToRemove.Contains(card)) continue;
                    // Removing backwards avoids repeatedly shifting the remaining controls.
                    cardsPanel.Controls.RemoveAt(index);
                    card.Dispose();
                }

                if (cardsPanel.Controls.Count == 0)
                {
                    cardsPanel.AutoScrollPosition = Point.Empty;
                    cardsPanel.Controls.Add(instructionLabel);
                }
                UpdateInstructionLayout();
            }
            finally
            {
                if (restoreVisibility) cardsPanel.Show();
                cardsPanel.ResumeLayout(true);
                if (parent != null) parent.ResumeLayout(true);
            }
        }

        private bool MoveFocusedCard(Keys keyData)
        {
            var direction = keyData & Keys.KeyCode;
            var modifiers = keyData & Keys.Modifiers;
            if ((direction != Keys.Left && direction != Keys.Right && direction != Keys.Up && direction != Keys.Down) ||
                (modifiers != Keys.None && modifiers != Keys.Shift && modifiers != (Keys.Control | Keys.Shift)))
            {
                return false;
            }

            var cards = GetResultCards();
            if (cards.Count == 0)
            {
                ClearFocusedCard();
                return false;
            }

            if (focusedCard == null)
            {
                var firstSelectedCard = cards.FirstOrDefault(selectedCards.Contains);
                if (firstSelectedCard == null) return false;
                SetFocusedCard(firstSelectedCard, false);
            }

            if (focusedCard.Parent != cardsPanel)
            {
                ClearFocusedCard();
                return false;
            }

            ImageCardControl nextCard = null;
            var index = cards.IndexOf(focusedCard);
            if (direction == Keys.Left && index > 0)
            {
                nextCard = cards[index - 1];
            }
            else if (direction == Keys.Right && index >= 0 && index < cards.Count - 1)
            {
                nextCard = cards[index + 1];
            }
            else if (direction == Keys.Up)
            {
                nextCard = FindVerticalNavigationCard(cards, focusedCard, true);
            }
            else if (direction == Keys.Down)
            {
                nextCard = FindVerticalNavigationCard(cards, focusedCard, false);
            }

            if (nextCard == null)
            {
                return true;
            }

            if ((modifiers & Keys.Shift) != 0)
                SelectRangeTo(nextCard, (modifiers & Keys.Control) != 0);
            else
                SetFocusedCard(nextCard, true);
            return true;
        }

        private ImageCardControl FindVerticalNavigationCard(
            List<ImageCardControl> cards,
            ImageCardControl currentCard,
            bool moveUp)
        {
            var currentCenter = GetCardCenter(currentCard);
            var candidates = cards
                .Where(card => card != currentCard)
                .Select(card => new
                {
                    Card = card,
                    Center = GetCardCenter(card)
                })
                .Where(item => moveUp ? item.Center.Y < currentCenter.Y : item.Center.Y > currentCenter.Y);

            if (moveUp)
            {
                return candidates
                    .OrderByDescending(item => item.Center.Y)
                    .ThenBy(item => Math.Abs(item.Center.X - currentCenter.X))
                    .Select(item => item.Card)
                    .FirstOrDefault();
            }

            return candidates
                .OrderBy(item => item.Center.Y)
                .ThenBy(item => Math.Abs(item.Center.X - currentCenter.X))
                .Select(item => item.Card)
                .FirstOrDefault();
        }

        private static Point GetCardCenter(Control card)
        {
            return new Point(card.Left + card.Width / 2, card.Top + card.Height / 2);
        }

        private List<ImageCardControl> GetResultCards()
        {
            return cardsPanel.Controls.OfType<ImageCardControl>().ToList();
        }

        private static int GetReplacementFocusIndex(
            List<ImageCardControl> allCards,
            ISet<ImageCardControl> removedCards)
        {
            var lastRemovedIndex = allCards.FindLastIndex(removedCards.Contains);
            return Math.Max(0, lastRemovedIndex - removedCards.Count + 1);
        }

        private void SetFocusedCard(ImageCardControl card, bool selectFocusedCard)
        {
            if (focusedCard != null && focusedCard != card)
            {
                focusedCard.IsKeyboardFocused = false;
            }

            focusedCard = card != null && card.Parent == cardsPanel ? card : null;

            if (focusedCard == null)
            {
                if (selectFocusedCard)
                {
                    ClearSelection();
                }

                return;
            }

            focusedCard.IsKeyboardFocused = true;
            cardsPanel.ScrollControlIntoView(focusedCard);
            // Keep keyboard commands on the card while allowing sidebar controls to use Enter normally.
            focusedCard.Select();

            if (!selectFocusedCard)
            {
                return;
            }

            ClearSelection();
            selectionAnchorCard = focusedCard;
            SetCardSelected(focusedCard, focusedCard.Result.Success);
        }

        private void ClearFocusedCard()
        {
            if (focusedCard != null)
            {
                focusedCard.IsKeyboardFocused = false;
                focusedCard = null;
            }
        }

        private void SelectAllResultCards()
        {
            ClearSelection();
            var cards = GetResultCards();
            foreach (var card in cards.Where(card => card.Result.Success))
            {
                SetCardSelected(card, true);
            }

            if (focusedCard == null) SetFocusedCard(cards.FirstOrDefault(), false);
            selectionAnchorCard = focusedCard;
        }

        private void ToggleCardSelection(ImageCardControl card)
        {
            SetCardSelected(card, !selectedCards.Contains(card));
        }

        private void DragSelectedCards()
        {
            var paths = selectedCards
                .Where(c => c.Result.Success && !string.IsNullOrEmpty(c.Result.OutputPath))
                .Select(c => c.Result.OutputPath)
                .ToArray();

            if (paths.Length == 0)
            {
                return;
            }

            var data = new DataObject();
            data.SetData(DataFormats.FileDrop, paths);
            DoDragDrop(data, DragDropEffects.Copy);
        }

        private void ApplyMarqueeSelection(Rectangle rectangle, bool additive)
        {
            foreach (var card in cardsPanel.Controls.OfType<ImageCardControl>().Where(card => card.Result.Success))
            {
                var intersects = rectangle.IntersectsWith(card.Bounds);
                if (!additive || intersects) SetCardSelected(card, intersects);
            }
        }

        private static Rectangle MakeRectangle(Point start, Point end)
        {
            return new Rectangle(
                Math.Min(start.X, end.X),
                Math.Min(start.Y, end.Y),
                Math.Abs(start.X - end.X),
                Math.Abs(start.Y - end.Y));
        }

        private Point ToContentPoint(Point clientPoint)
        {
            return new Point(
                clientPoint.X - cardsPanel.AutoScrollPosition.X,
                clientPoint.Y - cardsPanel.AutoScrollPosition.Y);
        }

        private Rectangle ContentToClientRectangle(Rectangle contentRectangle)
        {
            return new Rectangle(
                contentRectangle.X + cardsPanel.AutoScrollPosition.X,
                contentRectangle.Y + cardsPanel.AutoScrollPosition.Y,
                contentRectangle.Width,
                contentRectangle.Height);
        }

        private void UpdateInstructionLayout()
        {
            if (instructionLabel == null || cardsPanel == null || instructionLabel.Parent != cardsPanel)
            {
                return;
            }

            instructionLabel.Width = Math.Max(260, cardsPanel.ClientSize.Width - 24);
            instructionLabel.Height = Math.Max(160, cardsPanel.ClientSize.Height - 28);
        }

        private void SetStatusSafe(string text, int batchId)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string, int>(SetStatusSafe), text, batchId);
                return;
            }

            if (batchId != currentBatchId)
            {
                return;
            }

            SetStatus(text);
        }

        private void SetStatusThreadSafe(string text)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(SetStatusThreadSafe), text);
                return;
            }

            SetStatus(text);
        }

        private void ShowUpdateStatus(string version)
        {
            var message = UiText.UpdateAvailable + version + ".  ";
            SetStatus(message + UiText.Changelog);
            statusLabel.Links.Add(message.Length, UiText.Changelog.Length);
        }

        private void SetStatus(string text)
        {
            if (statusLabel.Links.Count > 0) statusLabel.Links.Clear();
            statusLabel.Text = text;
        }

        private void ShowProcessingOverlay(int total, int workerCount)
        {
            processingProgressBar.Maximum = Math.Max(1, total);
            processingProgressBar.Value = 0;
            processingLabel.Text = string.Format(UiText.Starting, total, workerCount);
            processingOverlay.Visible = true;
            processingOverlay.BringToFront();
            processingOverlay.Refresh();
        }

        private void UpdateProcessingOverlay(int done, int total)
        {
            if (!processingOverlay.Visible)
            {
                return;
            }

            processingProgressBar.Maximum = Math.Max(1, total);
            processingProgressBar.Value = Math.Max(0, Math.Min(processingProgressBar.Maximum, done));
            processingLabel.Text = string.Format(UiText.Progress, done, total);
        }

        private void HideProcessingOverlay()
        {
            processingOverlay.Visible = false;
        }
    }
}
