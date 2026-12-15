#requires -Version 7.0
# Read-only AMD ADL2 checks. No EDID bytes, monitor serials, registry changes or files.
$ErrorActionPreference = 'Stop'
if (-not $IsWindows -or -not [Environment]::Is64BitProcess) {
    throw 'Windows x64 PowerShell 7이 필요합니다.'
}
if (-not ('KvmAudit.AmdEdid' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;

namespace KvmAudit {
    public static class AmdEdid {
        // Windows x64 ADL2. Load the OS driver's DLL only, never a DLL from the ZIP.
        delegate IntPtr Alloc(int bytes);
        delegate int Create(Alloc alloc, int connectedOnly, out IntPtr ctx);
        delegate int Destroy(IntPtr ctx);
        delegate int Count(IntPtr ctx, out int count);
        delegate int Info(IntPtr ctx, IntPtr data, int bytes);
        delegate int Caps(IntPtr ctx, int adapterIndex, out int supported);
        delegate int Persistence(IntPtr ctx, out int current, out int defaults);

        static T Find<T>(IntPtr dll, string name) where T : Delegate {
            IntPtr entry;
            return NativeLibrary.TryGetExport(dll, name, out entry)
                ? Marshal.GetDelegateForFunctionPointer<T>(entry) : null;
        }

        static string State(int raw) {
            return raw == 1 ? "켜짐" : raw == 0 ? "꺼짐" : "미확인 (" + raw + ")";
        }

        static void ReadCaps(IntPtr dll, IntPtr ctx, StringBuilder report) {
            var count = Find<Count>(dll, "ADL2_Adapter_NumberOfAdapters_Get");
            var info = Find<Info>(dll, "ADL2_Adapter_AdapterInfo_Get");
            var caps = Find<Caps>(dll, "ADL2_Adapter_EDIDManagement_Caps");
            if (count == null || info == null || caps == null) {
                report.AppendLine("EDID 관리 지원 여부 미확인 (조회 함수 없음)");
                return;
            }
            int n;
            int rc = count(ctx, out n);
            if (rc != 0 || n < 1 || n > 256) {
                report.AppendLine("어댑터 수 미확인 (ADL " + rc + ", count " + n + ")");
                return;
            }

            // AMD AdapterInfo for Windows has nine 32-bit ints and six char[256] fields.
            // Read only iAdapterIndex, strAdapterName, and iPresent. Never print IDs.
            const int size = 9 * 4 + 6 * 256, nameOffset = 6 * 4 + 256;
            const int presentOffset = nameOffset + 2 * 256;
            byte[] data = new byte[checked(n * size)];
            for (int i = 0; i < n; i++)
                BitConverter.GetBytes(size).CopyTo(data, i * size);
            var pin = GCHandle.Alloc(data, GCHandleType.Pinned);
            try { rc = info(ctx, pin.AddrOfPinnedObject(), data.Length); }
            finally { pin.Free(); }
            if (rc != 0) {
                report.AppendLine("어댑터 조회 실패 (ADL " + rc + ")");
                return;
            }
            int seen = 0;
            for (int off = 0; off < data.Length; off += size) {
                if (BitConverter.ToInt32(data, off + presentOffset) != 1) continue;
                int index = BitConverter.ToInt32(data, off + 4);
                if (index < 0) continue;
                string name = Encoding.ASCII.GetString(data, off + nameOffset, 256).Split('\0')[0];
                if (!name.Contains("AMD", StringComparison.OrdinalIgnoreCase)
                    && !name.Contains("Radeon", StringComparison.OrdinalIgnoreCase)) continue;
                int supported;
                rc = caps(ctx, index, out supported);
                string result = rc != 0 ? "미확인 (ADL " + rc + ")"
                    : supported == 1 ? "지원" : supported == 0 ? "미지원" : "미확인";
                report.AppendLine(name + " [ADL " + index + "] EDID 관리 " + result);
                seen++;
            }
            if (seen == 0) report.AppendLine("활성 AMD 어댑터를 식별하지 못했습니다.");
        }

        public static string Run() {
            var report = new StringBuilder();
            string path = Path.Combine(Environment.SystemDirectory, "atiadlxx.dll");
            IntPtr dll;
            if (!File.Exists(path) || !NativeLibrary.TryLoad(path, out dll))
                return "AMD ADL을 시스템 폴더에서 불러올 수 없습니다. 지원 여부 미확인.";
            Alloc alloc = bytes => bytes > 0 ? Marshal.AllocHGlobal(bytes) : IntPtr.Zero;
            IntPtr ctx = IntPtr.Zero;
            try {
                var create = Find<Create>(dll, "ADL2_Main_Control_Create");
                var destroy = Find<Destroy>(dll, "ADL2_Main_Control_Destroy");
                if (create == null || destroy == null) return "ADL2 초기화 함수 없음. 지원 여부 미확인.";
                int rc = create(alloc, 1, out ctx);
                if (rc != 0 || ctx == IntPtr.Zero) return "ADL2 초기화 실패 (ADL " + rc + "). 지원 여부 미확인.";
                try {
                    ReadCaps(dll, ctx, report);
                    var get = Find<Persistence>(dll, "ADL2_Workstation_GlobalEDIDPersistence_Get");
                    if (get == null) report.AppendLine("시스템 EDID 유지 상태 미확인 (조회 함수 없음)");
                    else {
                        int current, defaults;
                        rc = get(ctx, out current, out defaults);
                        report.AppendLine(rc == 0 ? "시스템 EDID 유지 현재 " + State(current) + ", 기본 " + State(defaults)
                            : "시스템 EDID 유지 상태 미확인 (ADL " + rc + ")");
                    }
                } finally { destroy(ctx); }
            } finally {
                NativeLibrary.Free(dll);
                GC.KeepAlive(alloc);
            }
            return report.ToString().TrimEnd();
        }
    }
}
'@
}
[KvmAudit.AmdEdid]::Run()
'조회만 완료했습니다. 실제 연결 유지 여부는 KVM 전환을 측정해야 알 수 있습니다.'
