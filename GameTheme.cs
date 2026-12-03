using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace AetherVoice;

internal sealed class GameTheme : IDisposable
{
    private readonly IFontHandle font = Plugin.Interface.UiBuilder.FontAtlas.NewGameFontHandle(
        new GameFontStyle(GameFontFamily.Axis, 16));
    private bool warnedTheme;
    private bool warnedFont;
    private ImFontPtr messageFont;

    public void Draw(Action draw)
    {
        if (font.LoadException is { } error && !warnedFont)
        {
            warnedFont = true;
            Plugin.Log.Warning(error, "Unable to load the FFXIV UI font; using the Dalamud font.");
        }

        if (!TryReadPalette(out var palette))
        {
            if (!warnedTheme)
            {
                warnedTheme = true;
                Plugin.Log.Warning("FFXIV UI theme is unavailable; using the Dalamud theme until it is ready.");
            }
            draw();
            return;
        }
        warnedTheme = false;
        messageFont = ImGui.GetFont();
        using var fontScope = font.Push();
        PushColors(palette);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 3f);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3f);
        ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding, 3f);
        try
        {
            draw();
        }
        finally
        {
            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(32);
            messageFont = default;
        }
    }

    public void MessageText(string text)
    {
        if (messageFont.IsNull)
        {
            ImGui.TextWrapped(text);
            return;
        }
        ImGui.PushFont(messageFont);
        try { ImGui.TextWrapped(text); }
        finally { ImGui.PopFont(); }
    }

    private static unsafe bool TryReadPalette(out GameThemePalette palette)
    {
        var stage = AtkStage.Instance();
        if (stage == null || stage->AtkUIColorHolder == null ||
            stage->AtkUIColorHolder->UIColors.LongCount == 0 || stage->AtkUIColorHolder->ActiveColorThemeType > 7)
        {
            palette = default;
            return false;
        }
        var holder = stage->AtkUIColorHolder;
        var value = holder->GetColor(true, 1);
        var text = new Vector4((value & 255) / 255f, ((value >> 8) & 255) / 255f,
            ((value >> 16) & 255) / 255f, 1f);
        palette = GameThemePalette.Create(holder->ActiveColorThemeType, text);
        return true;
    }

    private static void PushColors(GameThemePalette p)
    {
        ImGui.PushStyleColor(ImGuiCol.Text, p.Text);
        ImGui.PushStyleColor(ImGuiCol.TextDisabled, Vector4.Lerp(p.Text, p.Background, 0.4f));
        ImGui.PushStyleColor(ImGuiCol.WindowBg, p.Background);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, p.Background);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, p.Background);
        ImGui.PushStyleColor(ImGuiCol.Border, p.Border);
        ImGui.PushStyleColor(ImGuiCol.TitleBg, p.Surface);
        ImGui.PushStyleColor(ImGuiCol.TitleBgActive, p.Surface);
        ImGui.PushStyleColor(ImGuiCol.TitleBgCollapsed, p.Surface);
        ImGui.PushStyleColor(ImGuiCol.FrameBg, p.Surface);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, p.Highlight);
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, p.Highlight);
        ImGui.PushStyleColor(ImGuiCol.Button, p.Surface);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, p.Highlight);
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, p.Highlight);
        ImGui.PushStyleColor(ImGuiCol.Header, p.Surface);
        ImGui.PushStyleColor(ImGuiCol.HeaderHovered, p.Highlight);
        ImGui.PushStyleColor(ImGuiCol.HeaderActive, p.Highlight);
        ImGui.PushStyleColor(ImGuiCol.CheckMark, p.Text);
        ImGui.PushStyleColor(ImGuiCol.Separator, p.Border);
        ImGui.PushStyleColor(ImGuiCol.SeparatorHovered, p.Highlight);
        ImGui.PushStyleColor(ImGuiCol.SeparatorActive, p.Highlight);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarBg, p.Background);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrab, p.Surface);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabHovered, p.Highlight);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabActive, p.Highlight);
        ImGui.PushStyleColor(ImGuiCol.SliderGrab, p.Border);
        ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, p.Highlight);
        ImGui.PushStyleColor(ImGuiCol.ResizeGrip, p.Surface);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripHovered, p.Highlight);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripActive, p.Highlight);
        ImGui.PushStyleColor(ImGuiCol.TextSelectedBg, p.Highlight);
    }

    public void Dispose() => font.Dispose();
}
