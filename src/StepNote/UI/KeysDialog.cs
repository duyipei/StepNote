namespace StepNote;
partial class PanelWindow
{
    void KeysDialog()
    {
        var dialog = new Window { Title = "StepNote · 快捷键", Owner = this, Width = 322, Height = 237, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Brush("#FBFAF7"), FontFamily = FontFamily };
        var p = new StackPanel { Margin = new Thickness(20) }; dialog.Content = p;
        ComboBox KeyRow(string name, string current)
        {
            var row = new DockPanel { Margin = new Thickness(0, 7, 0, 7) }; p.Children.Add(row);
            row.Children.Add(Txt(name + "    Alt +  ", 14)); var cb = new ComboBox { ItemsSource = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".Select(x => x.ToString()).ToList(), SelectedItem = current, Width = 90 }; row.Children.Add(cb); return cb;
        }
        var sk = KeyRow("显示 / 隐藏", prefs.ShowKey); var pk = KeyRow("鼠标穿透  ", prefs.PassKey);
        p.Children.Add(Txt("拖动边框缩放 · Esc 隐藏或返回", 12));
        p.Children.Add(Btn("保存快捷键", () =>
        {
            if (sk.SelectedIndex == pk.SelectedIndex) { MessageBox.Show(dialog, "请选择不同的按键。"); return; }
            var old = (prefs.ShowKey, prefs.PassKey); prefs.ShowKey = (string)sk.SelectedItem; prefs.PassKey = (string)pk.SelectedItem; BindKeys();
            if (!ShowKeyRegistered || !PassKeyRegistered) { (prefs.ShowKey, prefs.PassKey) = old; BindKeys(); MessageBox.Show(dialog, "按键已被占用，请换一组。"); return; }
            dialog.Close(); Dirty(false); Build();
        }, true));
        dialog.ShowDialog();
    }
}
