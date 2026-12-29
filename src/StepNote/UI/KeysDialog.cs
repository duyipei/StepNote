namespace StepNote;
partial class PanelWindow
{
    void KeysDialog()
    {
        var dialog = new Window
        {
            Title = "StepNote · 快捷键", Owner = this, Width = 336, SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = Paper, FontFamily = FontFamily, UseLayoutRounding = true
        };
        var p = new StackPanel { Margin = new Thickness(22, 19, 22, 20) };
        dialog.Content = p;
        p.Children.Add(Txt("全局快捷键", 18, true));
        var caption = Txt("即使浮窗已隐藏，也可以使用以下按键。", 12, false, Muted);
        caption.Margin = new Thickness(0, 5, 0, 13);
        p.Children.Add(caption);
        ComboBox KeyRow(string name, string current)
        {
            var row = new DockPanel { Margin = Pad(0, 6) };
            p.Children.Add(row);
            var cb = new ComboBox
            {
                ItemsSource = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".Select(x => x.ToString()).ToList(),
                SelectedItem = current, Width = 70, Height = 30, FontSize = 14,
                VerticalContentAlignment = VerticalAlignment.Center, HorizontalContentAlignment = HorizontalAlignment.Center
            };
            System.Windows.Automation.AutomationProperties.SetName(cb, name);
            Add(row, cb, Dock.Right);
            Add(row, Txt("Alt   +   ", 14, true, Muted), Dock.Right);
            row.Children.Add(Txt(name, 14));
            return cb;
        }
        var sk = KeyRow("显示或隐藏", prefs.ShowKey);
        var pk = KeyRow("鼠标穿透", prefs.PassKey);
        p.Children.Add(new Border { Height = 1, Background = Rule, Margin = Pad(0, 14) });
        var buttons = Line();
        buttons.HorizontalAlignment = HorizontalAlignment.Right;
        var cancel = Btn("取消", dialog.Close);
        cancel.Margin = new Thickness(0, 0, 8, 0);
        cancel.IsCancel = true;
        buttons.Children.Add(cancel);
        var save = Btn("保存设置", () =>
        {
            if (sk.SelectedIndex == pk.SelectedIndex) { MessageBox.Show(dialog, "请选择不同的按键。"); return; }
            var old = (prefs.ShowKey, prefs.PassKey); prefs.ShowKey = (string)sk.SelectedItem; prefs.PassKey = (string)pk.SelectedItem; BindKeys();
            if (!ShowKeyRegistered || !PassKeyRegistered) { (prefs.ShowKey, prefs.PassKey) = old; BindKeys(); MessageBox.Show(dialog, "按键已被占用，请换一组。"); return; }
            dialog.Close(); Dirty(false); Build();
        }, true);
        save.IsDefault = true;
        buttons.Children.Add(save);
        p.Children.Add(buttons);
        dialog.ShowDialog();
    }
}
