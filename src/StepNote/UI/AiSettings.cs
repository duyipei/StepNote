using System.Threading;
using System.Windows.Automation;
namespace StepNote;

partial class PanelWindow
{
    AiOptions Ai => prefs.Ai;

    void AiSettings()
    {
        CancelAi();
        var previous = (Ai.Enabled, Ai.AutoPaste, Ai.Expand, Ai.Active);
        var dialog = SettingsSheet();
        dialog.ShowDialog();
        if (previous != (Ai.Enabled, Ai.AutoPaste, Ai.Expand, Ai.Active)) ResetDraftChoice();
        Build();
    }

    AiSheet SettingsSheet()
    {
        var d = new AiSheet(this, "AI 设置");
        void Refresh()
        {
            d.BodyPanel.Children.Clear();
            d.Say("");
            void Update(Action change)
            {
                var old = (Ai.Enabled, Ai.ActiveId, Ai.AutoPaste, Ai.Expand);
                change();
                try { store.Save(); Refresh(); }
                catch
                {
                    (Ai.Enabled, Ai.ActiveId, Ai.AutoPaste, Ai.Expand) = old;
                    Refresh(); d.Say("保存设置失败，请检查数据目录。", true);
                }
            }
            d.AddBody(AiToggle("启用 AI 分步", Ai.Enabled, on => Update(() => Ai.Enabled = on), out _));
            d.AddBody(Caption("关闭后仍可使用本地分步。只有选中的服务会收到分析请求。"), 5);
            var top = new DockPanel();
            Add(top, ActionButton("plus", "添加", "添加 AI 服务", () => Edit(null), Strong), Dock.Right);
            top.Children.Add(Txt("我的服务", 14, true));
            d.AddBody(top, 14);
            void Edit(AiProfile? p)
            {
                var edit = ProfileSheet(d, p);
                edit.ShowDialog();
                Refresh();
            }

            if (Ai.Profiles.Count == 0)
            {
                var start = ActionButton("spark", "添加第一个服务", "添加服务", () => Edit(null), Strong);
                start.Background = Tint;
                start.MinHeight = 47;
                d.AddBody(start, 5);
            }
            foreach (var profile in Ai.Profiles)
            {
                bool current = profile.Id == Ai.ActiveId;
                var line = new DockPanel();
                var settings = Btn("编辑", () => Edit(profile));
                settings.Foreground = Body;
                Add(line, settings, Dock.Right);
                var pick = Btn("", () => Update(() => Ai.ActiveId = profile.Id));
                pick.Template = (ControlTemplate)Application.Current.FindResource("ListEntry");
                AutomationProperties.SetName(pick, "切换到 " + profile.Name);
                var content = new DockPanel();
                var badge = Rounded(DrawIcon("saved", current ? OnAccent : Brushes.Transparent, 14), current ? Accent : Paper, 10);
                badge.BorderBrush = current ? Accent : Tone("Outline");
                badge.BorderThickness = new Thickness(1);
                badge.Height = badge.Width = 19;
                badge.VerticalAlignment = VerticalAlignment.Center;
                badge.Margin = new Thickness(0, 0, 10, 0);
                Add(content, badge, Dock.Left);
                var name = Txt(profile.Name, 14, true, current ? Strong : Ink);
                var host = Uri.TryCreate(profile.Address, UriKind.Absolute, out var uri) ? uri.Host : "请检查地址";
                var info = Txt(profile.Model + "  ·  " + host, 11.5, false, Muted);
                content.Children.Add(new StackPanel { Children = { name, info } });
                pick.Content = content;
                pick.ToolTip = profile.Address;
                line.Children.Add(pick);
                var card = Well(line);
                if (current) { card.Background = Tint; card.BorderBrush = Accent; }
                d.AddBody(card, 6);
            }
            d.AddBody(new Border { Height = 1, Background = Rule }, 18);
            var auto = AiToggle("粘贴到空白步骤草稿时自动分析", Ai.AutoPaste, on => Update(() => Ai.AutoPaste = on), out _);
            auto.IsEnabled = Ai.Enabled && Ai.Active != null;
            auto.Opacity = auto.IsEnabled ? 1 : .5;
            d.AddBody(auto, 15);
            d.AddBody(Caption("开启后会把当次粘贴的纯文字发给当前服务，可能产生费用。图片和其他笔记留在本机。"), 5);
            d.AddBody(Txt("默认分析模式", 13, true), 17);
            d.AddBody(AiMode(Ai.Expand, on => Update(() => Ai.Expand = on)), 7);
        }
        Refresh();
        d.ActionKey("完成", d.Close, true);
        return d;
    }

    AiSheet ProfileSheet(Window owner, AiProfile? old)
    {
        var d = new AiSheet(owner, old == null ? "添加 AI 服务" : "编辑 AI 服务");
        var id = old?.Id ?? Guid.NewGuid().ToString("N");
        var provider = old?.Provider ?? "DeepSeek";
        var preset = AiProfile.Presets[provider];
        var name = AiField("配置名称", old?.Name ?? provider);
        var address = AiField("接口地址", old?.Address ?? preset.Address);
        var model = AiField("模型名称", old?.Model ?? preset.Models.FirstOrDefault() ?? "");
        var help = Caption("");
        var secret = new PasswordBox { Height = 22, Background = Brushes.Transparent, Foreground = Ink,
            BorderThickness = new Thickness(0), CaretBrush = Accent, SelectionBrush = Accent, FontSize = 14, VerticalContentAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(secret, "API Key");
        var keyHint = Caption("");
        var keyRow = new DockPanel();
        keyRow.Children.Add(Txt("API Key", 13, true));
        var removeKey = Btn("移除密钥", () => Remove(true));
        removeKey.Foreground = Tone("Danger");
        removeKey.FontSize = 12;
        keyRow.Children.Insert(0, removeKey);
        DockPanel.SetDock(removeKey, Dock.Right);
        bool hasKey = false;
        if (old != null && !testing)
        {
            try { hasKey = AiCredentials.Read(old) != null; }
            catch { d.Say("无法读取本机密钥，请检查系统凭据。", true); }
        }
        removeKey.Visibility = hasKey ? Visibility.Visible : Visibility.Collapsed;

        void Remove(bool keyOnly)
        {
            if (old == null || testing) return;
            var label = keyOnly ? "移除此服务的本机密钥" : "删除此配置及其本机密钥";
            if (MessageBox.Show(d, label + "？不会在服务商处撤销密钥。", "StepNote", MessageBoxButton.YesNo,
                MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            try
            {
                var oldKey = AiCredentials.Read(old);
                var position = Ai.Profiles.IndexOf(old);
                var prior = (Ai.ActiveId, Ai.AutoPaste);
                AiCredentials.Delete(old);
                if (!keyOnly) Ai.Profiles.Remove(old);
                if (Ai.ActiveId == old.Id)
                {
                    Ai.AutoPaste = false;
                    if (!keyOnly) Ai.ActiveId = "";
                }
                try { store.Save(); }
                catch
                {
                    if (!keyOnly) Ai.Profiles.Insert(position, old);
                    (Ai.ActiveId, Ai.AutoPaste) = prior;
                    if (oldKey != null) AiCredentials.Write(old, oldKey);
                    throw;
                }
                d.Close();
            }
            catch { d.Say("未能完整移除，请检查本机凭据和数据目录。", true); }
        }

        var models = AiDropdown("选择 ▾", () => preset.Models, value => model.Text = value);
        models.Margin = new Thickness(5, 0, 0, 0);
        void Describe()
        {
            address.IsReadOnly = provider is "DeepSeek" or "OpenAI";
            address.Foreground = address.IsReadOnly ? Muted : Ink;
            models.Visibility = preset.Models.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            help.Text = provider switch
            {
                AiProfile.Messages => "填写 ANTHROPIC_BASE_URL，使用 Bearer 令牌和 /v1/messages。",
                AiProfile.Custom => "填写含版本的基础地址或完整的 /chat/completions 地址。",
                AiProfile.Qwen => "默认北京地域。其他地域或专属空间请填写对应的兼容地址。",
                _ => "预设地址已填写。可选择常用模型，也可手动输入。"
            };
            keyHint.Text = hasKey && old?.Provider == provider && old.Address == address.Text.Trim()
                ? "已保存到 Windows 凭据管理器。留空沿用，输入新密钥可更新。"
                : "密钥仅用于此接口。请确认地址可信，尤其是自定义服务。";
        }
        Button? services = null;
        services = AiDropdown(provider + "   ▾", () => AiProfile.Presets.Keys, next =>
        {
            if (next == provider) return;
            if (name.Text == provider) name.Text = next;
            provider = next; preset = AiProfile.Presets[next];
            services!.Content = next + "   ▾";
            secret.Clear();
            address.Text = preset.Address;
            model.Text = preset.Models.FirstOrDefault() ?? "";
            Describe();
        });
        address.TextChanged += (_, _) => { secret.Clear(); Describe(); d.Say(""); };
        model.TextChanged += (_, _) => d.Say("");
        secret.PasswordChanged += (_, _) => d.Say("");
        Describe();
        d.AddBody(Txt("服务商", 13, true));
        d.AddBody(services, 6);
        d.AddBody(Txt("配置名称", 13, true), 13);
        d.AddBody(Well(name), 6);
        d.AddBody(Txt("接口地址", 13, true), 13);
        d.AddBody(Well(address), 6);
        d.AddBody(help, 5);
        d.AddBody(Txt("模型名称", 13, true), 13);
        var row = new DockPanel();
        Add(row, models, Dock.Right); row.Children.Add(Well(model));
        d.AddBody(row, 6);
        d.AddBody(keyRow, 13);
        var secretRow = new DockPanel();
        var visible = AiField("本次输入的密钥");
        visible.IsReadOnly = true;
        visible.IsUndoEnabled = false;
        visible.Visibility = Visibility.Collapsed;
        var reveal = Btn("按住查看", () => { }, false, "只显示本次输入的密钥");
        reveal.FontSize = 11.5;
        reveal.Foreground = Muted;
        reveal.Padding = Pad(5, 2);
        reveal.MinHeight = 22;
        reveal.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (secret.Password.Length == 0) return;
            e.Handled = true;
            reveal.CaptureMouse();
            visible.Text = secret.Password;
            secret.Visibility = Visibility.Collapsed;
            visible.Visibility = Visibility.Visible;
        };
        reveal.PreviewMouseLeftButtonUp += (_, _) => reveal.ReleaseMouseCapture();
        reveal.LostMouseCapture += (_, _) =>
        {
            visible.Clear();
            visible.Visibility = Visibility.Collapsed;
            secret.Visibility = Visibility.Visible;
        };
        Add(secretRow, reveal, Dock.Right);
        secretRow.Children.Add(new Grid { Children = { secret, visible } });
        d.AddBody(Well(secretRow), 5);
        d.AddBody(keyHint, 5);
        d.AddBody(Caption("测试连接仅发送内置示例，可能消耗少量额度。"), 9);

        (AiProfile profile, string key) Values()
        {
            var p = new AiProfile(id, name.Text.Trim(), provider, address.Text.Trim(), model.Text.Trim());
            if (p.Name.Length is < 1 or > 50) throw new AiException("请填写 1 到 50 个字的配置名称。");
            p.Endpoint();
            var key = secret.Password.Trim();
            if (key.Length == 0 && old != null && old.Provider == provider && old.Address == p.Address && !testing)
                key = AiCredentials.Read(old) ?? "";
            if (key.Length == 0) throw new AiException("请填写这个接口的 API Key。");
            return (p, key);
        }

        {
            var cancel = new CancellationTokenSource();
            d.Closed += (_, _) => { cancel.Cancel(); cancel.Dispose(); secret.Clear(); };
            Button? delete = null;
            if (old != null)
            {
                delete = d.ActionKey("删除", () => Remove(false));
                delete.Foreground = Tone("Danger");
            }
            var testButton = d.ActionKey("测试连接", () => { });
            testButton.Background = Soft;
            d.ActionKey("取消", d.Close);
            var save = d.ActionKey("保存", Save, true);
            testButton.Click += async (_, _) =>
            {
                try
                {
                    var (p, key) = Values();
                    testButton.IsEnabled = save.IsEnabled = d.BodyPanel.IsEnabled = false;
                    if (delete != null) delete.IsEnabled = false;
                    d.Say("正在测试分步能力…");
                    var output = testing
                        ? await (verifyService ?? throw new InvalidOperationException("Missing mock service"))(AiInput.Sample, cancel.Token)
                        : await AiClient.Default.Analyze(p, key, AiInput.Sample, cancel.Token);
                    if (!output.Any(x => x.ChildStep)) throw new AiException("服务已响应，但没有生成示例中的子步骤，请检查模型。");
                    if (d.IsVisible) d.Say($"连接成功 · 返回 {output.Count(x => x.TopStep)} 个主步骤、{output.Count(x => x.ChildStep)} 个子步骤。");
                }
                catch (OperationCanceledException) { }
                catch (AiException ex) { d.Say(ex.Message, true); }
                catch { d.Say("测试失败，请检查密钥或接口设置。", true); }
                finally
                {
                    if (d.IsVisible) testButton.IsEnabled = save.IsEnabled = d.BodyPanel.IsEnabled = true;
                    if (delete != null) delete.IsEnabled = true;
                }
            };
        }

        void Save()
        {
            if (testing) return;
            try
            {
                var (p, key) = Values();
                int index = old == null ? -1 : Ai.Profiles.IndexOf(old);
                var previous = Ai.ActiveId;
                var priorKey = AiCredentials.Read(p);
                AiCredentials.Write(p, key);
                if (index >= 0) Ai.Profiles[index] = p;
                else Ai.Profiles.Add(p);
                if (Ai.Active == null) Ai.ActiveId = p.Id;
                try { store.Save(); }
                catch
                {
                    if (index >= 0) Ai.Profiles[index] = old!;
                    else Ai.Profiles.Remove(p);
                    Ai.ActiveId = previous;
                    if (priorKey == null) AiCredentials.Delete(p);
                    else AiCredentials.Write(p, priorKey);
                    throw;
                }
                if (old != null && AiCredentials.Target(old) != AiCredentials.Target(p))
                {
                    try { AiCredentials.Delete(old); }
                    catch { MessageBox.Show(d, "已更新配置。旧地址的凭据未能移除，可在 Windows 凭据管理器中检查。", "StepNote"); }
                }
                d.Close();
            }
            catch (AiException ex) { d.Say(ex.Message, true); }
            catch { d.Say("保存失败，请检查系统凭据和本机存储。", true); }
        }
        return d;
    }
}
