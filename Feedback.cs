using pxdStandard;

// Send feedback (pxd App Standard rule 7): report a problem, ask a question or suggest an idea, in Auto Clicker's own
// dark WinForms look with the pxd title bar. The ticket itself is made by pxdFeedbackCore, the same as from the other
// pxd apps. One window at a time.
sealed class FeedbackForm : Form
{
    public const string AppName = "pxd Auto Clicker";
    static FeedbackForm? open;

    readonly Panel body = new() { Dock = DockStyle.Fill, Padding = new Padding(18, 12, 18, 14) };
    readonly pxdTitleBar bar;

    public static void Open(Form? owner)
    {
        if (open is { IsDisposed: false })
        {
            if (open.WindowState == FormWindowState.Minimized) open.WindowState = FormWindowState.Normal;
            open.Activate();
            return;
        }
        open = new FeedbackForm(owner);
        open.FormClosed += (_, _) => open = null;
        open.Show();
        open.Activate();
    }

    /// <summary>What goes with a ticket when "Include diagnostic info" is ticked: Auto Clicker's own settings
    /// (HKCU\Software\pxdAutoClicker), with anything that looks like a key or password left out.</summary>
    public static string Diagnostics()
    {
        var lines = new List<string>();
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\pxdAutoClicker");
            if (k is null) lines.Add("Settings: none saved yet");
            else
            {
                lines.Add("Settings:");
                foreach (var name in k.GetValueNames().Order())
                    lines.Add($"  {name} = {(pxdFeedbackCore.IsSecret(name) ? "(hidden)" : k.GetValue(name))}");
            }
            using var run = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            lines.Add($"Starts with Windows: {(run?.GetValue("pxdAutoClicker") is null ? "no" : "yes")}");
        }
        catch (Exception ex) { lines.Add($"(settings not read: {ex.Message})"); }
        return string.Join(Environment.NewLine, lines);
    }

    static Icon AppIcon(Size size)
    {
        using var s = typeof(FeedbackForm).Assembly.GetManifestResourceStream("app.ico");
        return s != null ? new Icon(s, size) : SystemIcons.Application;
    }

    public FeedbackForm(Form? owner = null)
    {
        Text = $"Send feedback · {AppName}";
        Icon = AppIcon(new Size(32, 32));
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 9);
        BackColor = pxdTheme.Back;
        ForeColor = pxdTheme.Text;
        TopMost = owner?.TopMost ?? false;
        StartPosition = owner is { Visible: true } ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen;
        if (owner is { Visible: true }) { StartPosition = FormStartPosition.Manual; Location = new Point(owner.Left + 20, owner.Top + 20); }
        bar = new pxdTitleBar(Text, AppIcon(new Size(64, 64)).ToBitmap());
        body.BackColor = pxdTheme.Back;
        Controls.Add(body);
        Controls.Add(bar); // added last so it docks first, above the body
        ShowForm();
    }

    int Px(int v) => (int)Math.Round(v * DeviceDpi / 96f);

    static Label Muted(string text, int width, float size = 9f) =>
        new() { Text = text, ForeColor = pxdTheme.Muted, AutoSize = true, MaximumSize = new Size(width, 0), Font = new Font("Segoe UI", size) };

    static TextBox Box(int max, bool multi = false) => new()
    {
        MaxLength = max, Multiline = multi, BorderStyle = BorderStyle.FixedSingle, BackColor = pxdTheme.Surface, ForeColor = pxdTheme.Text,
        ScrollBars = multi ? ScrollBars.Vertical : ScrollBars.None, AcceptsReturn = multi,
    };

    void ShowForm()
    {
        body.Controls.Clear();
        const int W = 440;
        int y = 4;
        Control Add(Control c, int gap = 4) { c.Left = 18; c.Top = y; body.Controls.Add(c); y = c.Bottom + gap; return c; }
        Label Head(string t) => (Label)Add(new Label { Text = t, AutoSize = true, ForeColor = pxdTheme.Muted, Font = new Font("Segoe UI Semibold", 9f) }, 2);

        Add(Muted(pxdFeedbackCore.Intro, W), 8);
        Head("What's it about?");
        var kind = new pxdComboBox { Width = W };
        kind.Items.AddRange(pxdFeedbackCore.Kinds.Select(k => (object)k.Label).ToArray());
        kind.SelectedIndex = 0;
        Add(kind, 8);
        Head("Subject (optional)");
        var subject = (TextBox)Add(Box(140), 8); subject.Width = W;
        Head("Message");
        var message = Box(8000, multi: true); message.Width = W; message.Height = Px(130);
        Add(message, 2);
        Add(Muted(pxdFeedbackCore.MessageHint, W, 8f), 8);
        Head("Your name (optional)");
        var name = (TextBox)Add(Box(100), 8); name.Width = W;
        Head("Your email (optional, for answers)");
        var email = (TextBox)Add(Box(200), 10); email.Width = W;
        var include = (pxdCheckBox)Add(new pxdCheckBox { Text = pxdFeedbackCore.IncludeLabel, Checked = true }, 4);
        var peekLink = (LinkLabel)Add(new LinkLabel { Text = "See what's sent", AutoSize = true, LinkColor = pxdTheme.HoverBorder, ActiveLinkColor = pxdTheme.Accent }, 4);
        var peek = Box(20000, multi: true);
        peek.ReadOnly = true; peek.WordWrap = false; peek.ScrollBars = ScrollBars.Both; peek.Width = W; peek.Height = Px(110);
        peek.Font = new Font("Consolas", 8.5f); peek.Visible = false;
        Add(peek, 4);
        var after = y;
        var privacy = Muted(pxdFeedbackCore.Privacy, W, 8f);
        var error = new Label { ForeColor = pxdTheme.Danger, AutoSize = true, MaximumSize = new Size(W, 0), Visible = false };
        var earlier = pxdFeedbackCore.Load().Tickets.Where(t => t.Link.Length > 0).Take(5).ToList();
        var tickets = new FlowLayoutPanel { AutoSize = true, MaximumSize = new Size(W, 0), BackColor = pxdTheme.Back };
        foreach (var t in earlier)
        {
            var l = new LinkLabel { Text = $"#{t.Number}", AutoSize = true, LinkColor = pxdTheme.HoverBorder, ActiveLinkColor = pxdTheme.Accent, Margin = new Padding(0, 0, 10, 0) };
            var link = t.Link;
            l.LinkClicked += (_, _) => pxdFeedbackCore.OpenLink(link);
            new ToolTip().SetToolTip(l, t.Subject);
            tickets.Controls.Add(l);
        }
        var send = new Button { Text = "Send", Width = Px(96), Height = Px(34) };
        var cancel = new Button { Text = "Cancel", Width = Px(86), Height = Px(34) };
        pxdTheme.PrimaryButton(send);
        pxdTheme.RaisedButton(cancel);
        body.Controls.AddRange([privacy, error, send, cancel]);
        Label? earlierHead = null;
        if (earlier.Count > 0)
        {
            earlierHead = new Label { Text = "Your earlier tickets", AutoSize = true, ForeColor = pxdTheme.Muted, Font = new Font("Segoe UI", 8f) };
            body.Controls.Add(earlierHead);
            body.Controls.Add(tickets);
        }

        // Everything under the diagnostics box moves when it opens or closes.
        void Layout_()
        {
            int yy = peek.Visible ? peek.Bottom + 6 : after;
            privacy.Location = new Point(18, yy); yy = privacy.Bottom + 6;
            if (earlierHead is not null) { earlierHead.Location = new Point(18, yy); tickets.Location = new Point(18, earlierHead.Bottom + 2); yy = tickets.Bottom + 6; }
            error.Location = new Point(18, yy); if (error.Visible) yy = error.Bottom + 6;
            send.Location = new Point(18 + W - send.Width, yy + 6);
            cancel.Location = new Point(send.Left - 8 - cancel.Width, yy + 6);
            ClientSize = new Size(W + 36, bar.Height + send.Bottom + 16);
        }
        peekLink.LinkClicked += (_, _) =>
        {
            peek.Visible = !peek.Visible;
            if (peek.Visible) peek.Text = pxdFeedbackCore.Diagnostics(AppName, Diagnostics).Replace("\n", "\r\n").Replace("\r\r\n", "\r\n");
            peekLink.Text = peek.Visible ? "Hide" : "See what's sent";
            Layout_();
        };
        void Fail(string text) { error.Text = text; error.Visible = true; Layout_(); }
        cancel.Click += (_, _) => Close();
        send.Click += async (_, _) =>
        {
            error.Visible = false;
            if (message.Text.Trim().Length < 5) { Fail(pxdFeedbackCore.TooShort); message.Focus(); return; }
            send.Enabled = false;
            send.Text = "Sending…";
            try
            {
                var r = pxdFeedbackCore.Make(AppName, kind.SelectedIndex, subject.Text, message.Text, name.Text, email.Text, include.Checked, Diagnostics);
                var sent = await pxdFeedbackCore.SendAsync(r);
                if (!IsDisposed) ShowThanks(sent, r.Email.Length > 0);
            }
            catch (InvalidOperationException ex)
            {
                if (IsDisposed) return;
                send.Enabled = true;
                send.Text = "Send";
                Fail(ex.Message);
            }
        };
        AcceptButton = null; // Enter makes new lines in the message
        CancelButton = cancel;
        Layout_();
        Shown += (_, _) => message.Focus();
    }

    void ShowThanks(pxdFeedbackCore.Sent sent, bool emailed)
    {
        body.Controls.Clear();
        const int W = 440;
        var title = new Label { Text = pxdFeedbackCore.ThanksTitle, AutoSize = false, Width = W, Height = Px(30), TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI Semibold", 13f), Left = 18, Top = 40 };
        var number = new Label { Text = $"#{sent.Number}", AutoSize = false, Width = W, Height = Px(54), TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 26f, FontStyle.Bold), ForeColor = pxdTheme.Accent, Left = 18, Top = title.Bottom + 4 };
        var text = new Label { Text = pxdFeedbackCore.ThanksText(emailed), AutoSize = false, Width = W, Height = Px(40), TextAlign = ContentAlignment.TopCenter, ForeColor = pxdTheme.Muted, Left = 18, Top = number.Bottom + 6 };
        var link = Box(500); link.Text = sent.Link; link.ReadOnly = true; link.Width = W; link.Left = 18; link.Top = text.Bottom + 8;
        var openB = new Button { Text = "Open my ticket", Width = Px(130), Height = Px(34), Enabled = sent.Link.Length > 0 };
        var close = new Button { Text = "Close", Width = Px(86), Height = Px(34) };
        pxdTheme.PrimaryButton(openB);
        pxdTheme.RaisedButton(close);
        openB.Left = 18 + (W - openB.Width - 8 - close.Width) / 2; openB.Top = link.Bottom + 16;
        close.Left = openB.Right + 8; close.Top = openB.Top;
        openB.Click += (_, _) => pxdFeedbackCore.OpenLink(sent.Link);
        close.Click += (_, _) => Close();
        body.Controls.AddRange([title, number, text, link, openB, close]);
        CancelButton = close;
    }
}
