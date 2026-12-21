// Caldas launcher, GPL-3.0-or-later
using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Linq;

namespace Caldas;
internal sealed record GraphicsCard(string Name,uint Vendor,ulong VideoBytes) {
    internal string? Recommended=>Vendor switch {
        0x10de when Name.Contains("RTX",StringComparison.OrdinalIgnoreCase)=>"DLSS",
        0x1002=>"FSR",0x8086=>"XeSS",_=>null
    };
    internal string Display=>VideoBytes==0?Name:Name+"   ·   "+(VideoBytes/1073741824d).ToString("0.#")+" GiB";
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Descriptor {
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string Name;
        public uint Vendor,Device,Subsystem,Revision;
        public UIntPtr DedicatedVideo,DedicatedSystem,SharedSystem;
        public long Luid;
        public uint Flags;
    }
    [DllImport("dxgi.dll",ExactSpelling=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int CreateDXGIFactory1(in Guid iid,out IntPtr factory);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int EnumAdapters1(IntPtr self,uint index,out IntPtr adapter);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int GetDesc1(IntPtr self,out Descriptor desc);
    static T Method<T>(IntPtr obj,int slot) where T:Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj),slot*IntPtr.Size));

    // IDXGIFactory1::EnumAdapters1 and IDXGIAdapter1::GetDesc1. Enumerate without
    // creating a device or overriding the operating system's GPU preference.
    internal static GraphicsCard Detect() {
        var devices=new List<GraphicsCard>();
        try {
            var iid=new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
            if(CreateDXGIFactory1(in iid,out var factory)>=0&&factory!=IntPtr.Zero) {
                try {
                    var next=Method<EnumAdapters1>(factory,12);
                    for(uint i=0;i<32&&next(factory,i,out var adapter)>=0&&adapter!=IntPtr.Zero;i++) {
                        try {
                            if(Method<GetDesc1>(adapter,10)(adapter,out var desc)>=0&&(desc.Flags&3)==0)
                                devices.Add(new GraphicsCard(desc.Name.Trim(),desc.Vendor,desc.DedicatedVideo.ToUInt64()));
                        } finally {Marshal.Release(adapter);}
                    }
                } finally {Marshal.Release(factory);}
            }
        } catch(Exception e) when(e is ExternalException or DllNotFoundException or EntryPointNotFoundException) {}
        return devices.OrderByDescending(x=>x.VideoBytes).FirstOrDefault()??new GraphicsCard("",0,0);
    }
}
