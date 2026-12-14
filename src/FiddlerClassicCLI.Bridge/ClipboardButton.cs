// Copies values with temporary feedback, content-sized width, and native keyboard and tooltip behavior.
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using FiddlerClassicCLI.Localization;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class ClipboardButton : PanelButton
{
    private LocaleCatalog _catalog = new LocaleCatalog(ResourceText.Locale);
    private string CopiedCaption => _catalog.Get("Panel.Copied");
    private readonly ToolTip _hint = new ToolTip { ShowAlways = true };
    private readonly System.Windows.Forms.Timer _feedbackTimer = new System.Windows.Forms.Timer { Interval = 1500 };
    private readonly Action<string> _writeClipboard;
    private string _caption = string.Empty;
    private bool _compact;
    private bool _defaultCaption = true;
    private bool _copied;

    /// <summary>Reads the current value only when activated. Values never enter the tooltip.</summary>
    internal Func<string?>? GetCopyText { get; set; }
    internal string MnemonicText => _caption;

    internal string ToolTipText
    {
        get => _hint.GetToolTip(this);
        set => _hint.SetToolTip(this, value);
    }

    public override string Text
    {
        get => base.Text;
        set { _defaultCaption = false; _caption = value ?? string.Empty; UpdatePresentation(); }
    }

    internal bool Compact
    {
        get => _compact;
        set
        {
            if (_compact == value) return;
            _compact = value;
            UpdatePresentation();
        }
    }

    internal ClipboardButton() : this(Clipboard.SetText) { }

    /// <summary>Creates a clipboard action with an injectable writer for isolated STA checks.</summary>
    /// <param name="writeClipboard">Writes the value or throws when the clipboard is unavailable.</param>
    /// <param name="catalog">Optional instance-owned presentation catalog.</param>
    internal ClipboardButton(Action<string> writeClipboard, LocaleCatalog? catalog = null)
    {
        _writeClipboard = writeClipboard ?? throw new ArgumentNullException(nameof(writeClipboard));
        if (catalog is not null) _catalog = catalog;
        Text = _catalog.Get("Panel.Copy");
        _defaultCaption = true;
        TextImageRelation = TextImageRelation.ImageBeforeText;
        ToolTipText = _catalog.Get("Panel.CopyHint");
        _feedbackTimer.Tick += (_, _) => RestoreCaption();
        UpdateImage();
    }

    /// <summary>Rerenders feedback without restarting its timer or changing the value provider.</summary>
    /// <param name="catalog">The owning panel or dialog's resolved presentation locale.</param>
    internal void SetLocale(LocaleCatalog catalog)
    {
        _catalog = catalog;
        if (_defaultCaption)
        {
            _caption = _catalog.Get("Panel.Copy");
            ToolTipText = _catalog.Get("Panel.CopyHint");
        }
        UpdatePresentation();
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if (IsDisposed || Disposing) return;
        var text = GetCopyText?.Invoke();
        if (string.IsNullOrEmpty(text))
        {
            RestoreCaption();
            return;
        }
        try
        {
            _writeClipboard(text!);
        }
        catch (ExternalException)
        {
            RestoreCaption();
            // Keep potentially sensitive values out of error text and clipboard diagnostics.
            if (IsHandleCreated) _hint.Show(_catalog.Get("Panel.ClipboardBusy"), this, 2000);
            return;
        }
        _feedbackTimer.Stop();
        _copied = true;
        UpdatePresentation();
        _feedbackTimer.Start();
    }

    private void RestoreCaption()
    {
        _feedbackTimer.Stop();
        _copied = false;
        UpdatePresentation();
    }

    private void UpdatePresentation()
    {
        base.Text = _copied ? CopiedCaption : _compact ? string.Empty : _caption;
        ImageAlign = _compact ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft;
        Image = _compact && _copied ? null : _clipboardImage;
        Parent?.PerformLayout(this, nameof(Text));
    }

    protected override bool ProcessMnemonic(char charCode)
    {
        if (CanSelect && IsMnemonic(charCode, MnemonicText))
        {
            PerformClick();
            return true;
        }
        return base.ProcessMnemonic(charCode);
    }

    public override Size GetPreferredSize(Size proposedSize)
        => GetPresentationSize(_compact);

    private Font? _cachedFont;
    private Padding _cachedPadding;
    private string? _cachedCaption;
    private string? _cachedCopiedCaption;
    private int _cachedImageWidth = -1;
    private Size _cachedFullSize;
    private Size _cachedCompactSize;

    internal Size GetPresentationSize(bool compact)
    {
        var font = Font;
        var padding = Padding;
        var imageWidth = _clipboardImage?.Width ?? 0;
        var copiedCaption = CopiedCaption;
        if (!ReferenceEquals(_cachedFont, font)
            || _cachedPadding != padding
            || !string.Equals(_cachedCaption, _caption, StringComparison.Ordinal)
            || !string.Equals(_cachedCopiedCaption, copiedCaption, StringComparison.Ordinal)
            || _cachedImageWidth != imageWidth)
        {
            var fullNormal = MeasureContent(_caption, imageWidth);
            var fullFeedback = MeasureContent(copiedCaption, imageWidth);
            var compactNormal = MeasureContent(string.Empty, imageWidth);
            var compactFeedback = MeasureContent(copiedCaption, 0);
            _cachedFullSize = new Size(Math.Max(fullNormal.Width, fullFeedback.Width), Math.Max(fullNormal.Height, fullFeedback.Height));
            _cachedCompactSize = new Size(Math.Max(compactNormal.Width, compactFeedback.Width), Math.Max(compactNormal.Height, compactFeedback.Height));
            _cachedFont = font;
            _cachedPadding = padding;
            _cachedCaption = _caption;
            _cachedCopiedCaption = copiedCaption;
            _cachedImageWidth = imageWidth;
        }

        return compact ? _cachedCompactSize : _cachedFullSize;
    }

    private Size MeasureContent(string text, int imageWidth)
    {
        var textWidth = string.IsNullOrEmpty(text)
            ? 0
            : TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.SingleLine).Width;
        return new Size(textWidth + imageWidth + Padding.Horizontal + 12,
            PanelStyle.ButtonHeight(Font) + Padding.Vertical);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _feedbackTimer.Stop();
            _feedbackTimer.Dispose();
            _hint.Dispose();
            GetCopyText = null;
            Image = null;
            _clipboardImage?.Dispose();
            _clipboardImage = null;
        }
        base.Dispose(disposing);
    }
}
