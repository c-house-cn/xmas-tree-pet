using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace XmasTreePet
{
    public class PolaroidInspectorPopup : Window
    {
        private readonly Image _photoView;
        private readonly TextBox _captionBox;
        private PolaroidItem _currentItem;
        private readonly Action _onStateChanged;
        private readonly Action<PolaroidItem> _onDeleteRequested;
        private readonly Action _onAddMoreRequested;

        public PolaroidInspectorPopup(Action onStateChanged, Action<PolaroidItem> onDeleteRequested, Action onAddMoreRequested)
        {
            _onStateChanged = onStateChanged;
            _onDeleteRequested = onDeleteRequested;
            _onAddMoreRequested = onAddMoreRequested;

            Title = "拍立得纪念卡";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            ResizeMode = ResizeMode.NoResize;

            Border outerCard = new Border();
            outerCard.Width = 286;
            outerCard.Padding = new Thickness(15, 15, 15, 18);
            outerCard.CornerRadius = new CornerRadius(8);
            outerCard.Background = new LinearGradientBrush(
                Color.FromRgb(253, 250, 243),
                Color.FromRgb(243, 236, 223),
                new Point(0, 0), new Point(1, 1));
            outerCard.BorderBrush = new SolidColorBrush(Color.FromRgb(224, 204, 168));
            outerCard.BorderThickness = new Thickness(1.2);
            outerCard.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 28,
                ShadowDepth = 8,
                Opacity = 0.55
            };

            StackPanel stack = new StackPanel();

            // Top header bar with golden clip motif & close button
            DockPanel topBar = new DockPanel();
            topBar.Margin = new Thickness(0, 0, 0, 9);

            TextBlock badge = new TextBlock();
            badge.Text = "📌 圣诞树拍立得相纸";
            badge.FontSize = 12;
            badge.FontWeight = FontWeights.SemiBold;
            badge.Foreground = new SolidColorBrush(Color.FromRgb(132, 98, 52));
            DockPanel.SetDock(badge, Dock.Left);

            Button closeBtn = BuildSmallButton("✕", Color.FromRgb(236, 228, 214), Color.FromRgb(92, 74, 52));
            closeBtn.Width = 24;
            closeBtn.Height = 24;
            closeBtn.Padding = new Thickness(0);
            closeBtn.HorizontalAlignment = HorizontalAlignment.Right;
            closeBtn.Click += delegate { Hide(); };
            DockPanel.SetDock(closeBtn, Dock.Right);

            topBar.Children.Add(closeBtn);
            topBar.Children.Add(badge);
            stack.Children.Add(topBar);

            // Inner Polaroid glossy photo window
            Border photoFrame = new Border();
            photoFrame.Width = 254;
            photoFrame.Height = 242;
            photoFrame.Background = new SolidColorBrush(Color.FromRgb(28, 26, 24));
            photoFrame.BorderBrush = new SolidColorBrush(Color.FromRgb(210, 198, 178));
            photoFrame.BorderThickness = new Thickness(1);
            photoFrame.ClipToBounds = true;

            _photoView = new Image();
            _photoView.Stretch = Stretch.UniformToFill;
            _photoView.HorizontalAlignment = HorizontalAlignment.Center;
            _photoView.VerticalAlignment = VerticalAlignment.Center;
            photoFrame.Child = _photoView;
            stack.Children.Add(photoFrame);

            // Editable handwritten-style Polaroid bottom margin caption
            TextBlock hint = new TextBlock();
            hint.Text = "✏️ 相纸底部寄语（修改后自动保存）：";
            hint.FontSize = 11;
            hint.Foreground = new SolidColorBrush(Color.FromRgb(146, 122, 88));
            hint.Margin = new Thickness(0, 10, 0, 4);
            stack.Children.Add(hint);

            _captionBox = new TextBox();
            _captionBox.FontSize = 14;
            _captionBox.FontFamily = new FontFamily("Segoe Print, KaiTi, STKaiti, Microsoft YaHei");
            _captionBox.Foreground = new SolidColorBrush(Color.FromRgb(64, 48, 32));
            _captionBox.Background = new SolidColorBrush(Color.FromArgb(140, 255, 255, 255));
            _captionBox.BorderBrush = new SolidColorBrush(Color.FromRgb(218, 198, 162));
            _captionBox.BorderThickness = new Thickness(1);
            _captionBox.Padding = new Thickness(8, 5, 8, 5);
            _captionBox.MaxLength = 28;
            _captionBox.TextAlignment = TextAlignment.Center;
            _captionBox.TextChanged += OnCaptionTextChanged;
            _captionBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter || e.Key == Key.Escape)
                {
                    e.Handled = true;
                    Hide();
                }
            };
            stack.Children.Add(_captionBox);

            // Action buttons row
            StackPanel actions = new StackPanel();
            actions.Orientation = Orientation.Horizontal;
            actions.HorizontalAlignment = HorizontalAlignment.Center;
            actions.Margin = new Thickness(0, 12, 0, 0);

            Button btnMore = BuildSmallButton("📷 再挂一张", Color.FromRgb(40, 118, 76), Colors.White);
            btnMore.Margin = new Thickness(0, 0, 8, 0);
            btnMore.Click += delegate
            {
                if (_onAddMoreRequested != null) _onAddMoreRequested();
            };

            Button btnDelete = BuildSmallButton("🗑️ 取下相纸", Color.FromRgb(204, 62, 68), Colors.White);
            btnDelete.Margin = new Thickness(0, 0, 8, 0);
            btnDelete.Click += delegate
            {
                if (_currentItem != null && _onDeleteRequested != null)
                {
                    PolaroidItem target = _currentItem;
                    Hide();
                    _onDeleteRequested(target);
                }
            };

            Button btnDone = BuildSmallButton("完成", Color.FromRgb(230, 214, 184), Color.FromRgb(72, 54, 32));
            btnDone.Click += delegate { Hide(); };

            actions.Children.Add(btnMore);
            actions.Children.Add(btnDelete);
            actions.Children.Add(btnDone);
            stack.Children.Add(actions);

            outerCard.Child = stack;
            outerCard.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) DragMove();
            };
            Content = outerCard;

            Deactivated += delegate { Hide(); };
        }

        private static Button BuildSmallButton(string text, Color bg, Color fg)
        {
            Button b = new Button();
            b.Content = text;
            b.FontSize = 12;
            b.FontWeight = FontWeights.Medium;
            b.Padding = new Thickness(10, 5, 10, 5);
            b.Foreground = new SolidColorBrush(fg);
            b.Background = new SolidColorBrush(bg);
            b.BorderBrush = new SolidColorBrush(Color.FromArgb(50, 0, 0, 0));
            b.BorderThickness = new Thickness(1);
            b.Cursor = Cursors.Hand;
            return b;
        }

        public void Inspect(PolaroidItem item, double anchorScreenX, double anchorScreenY)
        {
            if (item == null) return;
            _currentItem = item;
            _photoView.Source = item.PhotoImage;
            _captionBox.Text = item.Caption ?? "";

            double screenW = SystemParameters.PrimaryScreenWidth;
            double screenH = SystemParameters.PrimaryScreenHeight;
            double targetLeft = anchorScreenX - 315;
            if (targetLeft < 24) targetLeft = anchorScreenX + 55;
            targetLeft = Math.Max(16, Math.Min(screenW - 310, targetLeft));
            double targetTop = Math.Max(24, Math.Min(screenH - 420, anchorScreenY - 170));

            Left = targetLeft;
            Top = targetTop;
            Show();
            Activate();
            _captionBox.Focus();
            _captionBox.SelectAll();
        }

        private void OnCaptionTextChanged(object sender, TextChangedEventArgs e)
        {
            if (_currentItem != null)
            {
                _currentItem.Caption = _captionBox.Text;
                if (_onStateChanged != null) _onStateChanged();
            }
        }
    }
}
