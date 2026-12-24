// Generated from the SDK's interfaces: the members the mod does not use.
using LocalExile.Client.Sdk.Engine;

partial class FakeDraw
{
    public void SetPassthroughHotkeys(ReadOnlySpan<ushort> virtualKeys) { }
    public void SetHotkeyCapture(bool capturing) { }
    public void SetNextWindowPos(float x, float y, OverlayCond cond = OverlayCond.FirstUseEver, float pivotX = 0f, float pivotY = 0f) { }
    public void SetNextWindowSize(float width, float height, OverlayCond cond = OverlayCond.FirstUseEver) { }
    public void SetNextWindowSizeConstraints(float minW, float minH, float maxW, float maxH) { }
    public void SetNextWindowBgAlpha(float alpha) { }
    public void SetNextItemWidth(float width) { }
    public void SetKeyboardFocusHere(int offset = 0) { }
    public void SetScrollHereY(float centerYRatio = 1.0f) { }
    public bool BeginWindow(string title, ref bool open, OverlayWindowFlags flags = OverlayWindowFlags.None) { return default!; }
    public void BeginWindow(string title, OverlayWindowFlags flags = OverlayWindowFlags.None) { }
    public void EndWindow() { }
    public void BeginChild(string id, float width = 0f, float height = 0f, OverlayChildFlags childFlags = OverlayChildFlags.None, OverlayWindowFlags windowFlags = OverlayWindowFlags.None) { }
    public void EndChild() { }
    public void BeginTabBar(string id, uint flags = 0) { }
    public void EndTabBar() { }
    public bool BeginTabItem(string label, OverlayTabItemFlags flags = OverlayTabItemFlags.None) { return default!; }
    public void EndTabItem() { }
    public void BeginTable(string id, int columns, OverlayTableFlags flags = OverlayTableFlags.DataTable, float outerWidth = 0f, float outerHeight = 0f) { }
    public void TableSetupColumn(string label, OverlayTableColumnFlags flags = OverlayTableColumnFlags.None, float initWidthOrWeight = 0f) { }
    public void TableSetupScrollFreeze(int cols, int rows) { }
    public void TableHeadersRow() { }
    public void TableNextRow(uint rowFlags = 0, float minRowHeight = 0f) { }
    public void TableNextColumn() { }
    public void TableSetColumnIndex(int columnIndex) { }
    public void EndTable() { }
    public bool BeginCollapsingHeader(string label, OverlayTreeNodeFlags flags = OverlayTreeNodeFlags.None, bool? forceOpen = null) { return default!; }
    public void EndCollapsingHeader() { }
    public void BeginGroup() { }
    public void EndGroup() { }
    public bool BeginPopupModal(string title, bool openNow = false, OverlayWindowFlags flags = OverlayWindowFlags.AlwaysAutoResize) { return default!; }
    public void CloseCurrentPopup() { }
    public void EndPopup() { }
    public void BeginItemTooltip() { }
    public void EndTooltip() { }
    public void BeginDisabled(bool disabled = true) { }
    public void EndDisabled() { }
    public void SameLine(float offsetFromStartX = 0f, float spacing = -1f) { }
    public void Separator() { }
    public void SeparatorText(string label) { }
    public void Spacing() { }
    public void Dummy(float width, float height) { }
    public void Indent(float width = 0f) { }
    public void Unindent(float width = 0f) { }
    public void PushId(int id) { }
    public void PushId(string id) { }
    public void PopId() { }
    public void PushStyleColor(int imguiColIndex, uint abgr) { }
    public void PopStyleColor(int count = 1) { }
    public void PushStyleVar(int imguiStyleVarIndex, float value) { }
    public void PushStyleVar(int imguiStyleVarIndex, float x, float y) { }
    public void PopStyleVar(int count = 1) { }
    public void SetCursorPosX(float x) { }
    public void SetCursorPosY(float y) { }
    public void Text(string text) { }
    public void TextColored(uint abgr, string text) { }
    public void TextWrapped(string text, uint? abgr = null) { }
    public void TextDisabled(string text) { }
    public void BulletText(string text) { }
    public void ProgressBar(float fraction, float width = -1f, float height = 0f, string? overlay = null) { }
    public void BadgeChip(string label, uint backgroundAbgr, uint foregroundAbgr) { }
    public bool Button(string label, float width = 0f, float height = 0f) { return default!; }
    public bool SmallButton(string label) { return default!; }
    public bool CopyButton(string label, string textToCopy) { return default!; }
    public bool Checkbox(string label, ref bool value) { return default!; }
    public bool Selectable(string label, bool selected = false, OverlaySelectableFlags flags = OverlaySelectableFlags.None, float width = 0f, float height = 0f) { return default!; }
    public OverlayInputTextResult InputText( string label, ref string value, string? hint = null, int maxLength = 512, OverlayInputTextFlags flags = OverlayInputTextFlags.None, bool forceSetBuffer = false) { return default!; }
    public bool SliderFloat(string label, ref float value, float min, float max, string format = "%.2f") { return default!; }
    public bool SliderInt(string label, ref int value, int min, int max, string format = "%d") { return default!; }
    public bool InputInt(string label, ref int value, int step = 1) { return default!; }
    public bool Combo(string label, ref int selectedIndex, IReadOnlyList<string> items) { return default!; }
    public void Image(OverlayTextureHandle texture, float width, float height, float uv0X = 0f, float uv0Y = 0f, float uv1X = 1f, float uv1Y = 1f) { }
    public void CanvasLine(float x0, float y0, float x1, float y1, uint abgr, float thickness = 1f) { }
    public void CanvasRect(float x0, float y0, float x1, float y1, uint abgr, bool filled = false, float thickness = 1f) { }
    public void CanvasCircle(float cx, float cy, float radius, uint abgr, bool filled = true, float thickness = 1f) { }
    public void CanvasTriangle(float x0, float y0, float x1, float y1, float x2, float y2, uint abgr, bool filled = true) { }
    public void CanvasText(float x, float y, uint abgr, string text) { }
    public void EndCanvas() { }
    public void BeginPlot(string title, float width = -1f, float height = 160f, string? xLabel = null, string? yLabel = null, bool autoFit = true, double yMin = 0.0, double yMax = 0.0, uint plotFlags = 0) { }
    public void PlotLine(string label, ReadOnlySpan<float> values, uint abgr, bool shaded = false, float xStart = 0f, float xStep = 1f) { }
    public void PlotLineXY(string label, ReadOnlySpan<float> xs, ReadOnlySpan<float> ys, uint abgr) { }
    public void PlotHorizontalLine(string label, double yValue, uint abgr) { }
    public void EndPlot() { }
}

partial class FakeOverlay
{
    public void SetConfig(OverlayConfig config) { }
    public IDisposable RegisterTab(OverlayTabDescriptor descriptor, Action<IOverlayDraw> onDraw) { return default!; }
    public Task<byte[]?> CaptureScreenshotPngAsync(bool includeOverlay = true, int timeoutMs = 3000, CancellationToken cancellationToken = default) { return default!; }
    public IReadOnlyList<OverlayLogEntry> GetRecentLogs(int maxCount = 500) { return default!; }
    public bool SetWindowMode(OverlayWindowMode mode, int width = 0, int height = 0) { return default!; }
    public bool SendSyntheticInput(OverlaySyntheticInputKind kind, uint code = 0, int x = 0, int y = 0, int delta = 0) { return default!; }
    public IDisposable RegisterControlAction(string name, Func<string?, string> handler) { return default!; }
    public bool TryInvokeControlAction(string name, string? requestJson, out string responseJson) { responseJson = default!; return default!; }
    public IReadOnlyList<string> GetLoadedModSummaries() { return default!; }
}
