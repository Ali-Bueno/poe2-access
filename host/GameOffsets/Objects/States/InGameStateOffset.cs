namespace GameOffsets.Objects.States
{
    using System;
    using System.Runtime.InteropServices;

    // Ghidra function ref: search for "Abnormal disconnect: "
    [StructLayout(LayoutKind.Explicit, Pack = 1)]
    public struct InGameStateOffset
    {
        [FieldOffset(0x290)] public IntPtr AreaInstanceData; // contains area level
        [FieldOffset(0x328)] public IntPtr WorldData; // contains area name

        // 1.0 keeps one set of UI objects at +0x2E8, the active input mode's (0.5.x kept one per mode, 0x28 bytes each): the UI
        // manager at +0x2E8, the two players' cursor hosts at +0x2F0, the UI root at +0x308 and a byte at +0x318 set while they
        // exist (exe 27308842, builder 0x11CBA00, readers 0x134EBF and 0x18D9B7; docs/research/exe-layouts.md).
        [FieldOffset(0x308)] public IntPtr UiRootStructPtr; // UiRootStruct
        [FieldOffset(0x308)] public IntPtr GamepadUiRootStructPtr; // UiRootStruct for controller mode
        [FieldOffset(0x2F0)] public IntPtr MouseOverHostPtr; // 1st hop towards the entity under the cursor
    }

    // Pointer chain to the "MouseOver" entity (the TRUE entity currently under the cursor,
    // monsters included). Verified live in PoE2 v0.5.4:
    //   host = ReadPtr(InGameState + 0x2F0) since 1.0 (the hops after it as before)
    //   sub  = ReadPtr(host        + 0x3F0)
    //   ent  = ReadPtr(sub         + 0xA8)   // 0 when nothing hovered
    [StructLayout(LayoutKind.Explicit, Pack = 1)]
    public struct MouseOverHostStruct
    {
        [FieldOffset(0x3F0)] public IntPtr MouseOverSubPtr;
    }

    [StructLayout(LayoutKind.Explicit, Pack = 1)]
    public struct MouseOverSubStruct
    {
        [FieldOffset(0xA8)] public IntPtr EntityPtr; // 0 when nothing hovered
    }
    
    [StructLayout(LayoutKind.Explicit, Pack = 1)]
    public struct UiRootStruct
    {
        [FieldOffset(0x340)] public IntPtr UiRootPtr; // contains self pointer
        [FieldOffset(0xBE0)] public IntPtr GameUiPtr; // contains self pointer
        [FieldOffset(0xBE8)] public IntPtr GameUiControllerPtr; // contains self pointer
    }
}
