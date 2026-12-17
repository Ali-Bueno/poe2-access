// PoBCalc: runs Path of Building Community (PoE 2)'s own calculations without its window, for the mod.
// It loads the LuaJIT library of the Path of Building folder (lua51.dll), runs driver.lua there (after Path of
// Building's HeadlessWrapper.lua), and driver.lua writes each version's numbers to the output file as "key=value"
// lines. Nothing touches the game; the mod starts it, waits for it and reads the file.
//
//   PoBCalc.exe <Path of Building folder> <driver.lua> <list file> <out.txt>
//
// The list file names the character files to calculate, one path a line: the first is the character as it is, the
// others the same with one thing changed. Path of Building starts once for all of them.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

if (args.Length < 4)
{
    Console.Error.WriteLine("PoBCalc <Path of Building folder> <driver.lua> <list file> <out.txt>");
    return 1;
}

string pob = args[0], driver = args[1], listFile = args[2], outFile = args[3];
Directory.SetCurrentDirectory(pob);
NativeLibrary.SetDllImportResolver(typeof(Lua).Assembly, (name, _, _) => name == "lua51" ? NativeLibrary.Load(Path.Combine(pob, "lua51.dll")) : IntPtr.Zero);
var state = Lua.luaL_newstate();
Lua.luaL_openlibs(state);
var prelude = $"POBCALC_LIST=[==[{Slashes(listFile)}]==] POBCALC_OUT=[==[{Slashes(outFile)}]==] POBCALC_DIR=[==[{Slashes(Path.GetDirectoryName(Path.GetFullPath(driver)) ?? ".")}]==]";
var code = Run(prelude, "prelude");
if (code == 0)
{
    code = Run(File.ReadAllText(driver), "driver");
}

Lua.lua_close(state);
return code;

static string Slashes(string path) => path.Replace('\\', '/');

int Run(string text, string name)
{
    var bytes = Encoding.UTF8.GetBytes(text);
    var result = Lua.luaL_loadbuffer(state, bytes, (UIntPtr)bytes.Length, "=" + name);
    if (result == 0)
    {
        result = Lua.lua_pcall(state, 0, 0, 0);
    }

    if (result == 0)
    {
        return 0;
    }

    var message = Lua.lua_tolstring(state, -1, out var length) is var pointer && pointer != IntPtr.Zero ? Marshal.PtrToStringUTF8(pointer, (int)length) : "?";
    File.AppendAllText(outFile, "error=" + message.Replace("\n", " | ") + "\n");
    Console.Error.WriteLine(message);
    return 2;
}

internal static class Lua
{
    [DllImport("lua51", CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr luaL_newstate();

    [DllImport("lua51", CallingConvention = CallingConvention.Cdecl)]
    public static extern void luaL_openlibs(IntPtr state);

    [DllImport("lua51", CallingConvention = CallingConvention.Cdecl)]
    public static extern int luaL_loadbuffer(IntPtr state, byte[] buffer, UIntPtr size, string name);

    [DllImport("lua51", CallingConvention = CallingConvention.Cdecl)]
    public static extern int lua_pcall(IntPtr state, int arguments, int results, int handler);

    [DllImport("lua51", CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr lua_tolstring(IntPtr state, int index, out UIntPtr length);

    [DllImport("lua51", CallingConvention = CallingConvention.Cdecl)]
    public static extern void lua_close(IntPtr state);
}
