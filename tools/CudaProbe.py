"""Windows x64 CUDA 드라이버 자가 검사. 외부 패키지나 CUDA Toolkit은 필요 없습니다."""
import argparse
import csv
import ctypes as C
import datetime
import os
from pathlib import Path
import time

PTX = b""".version 7.0
.target sm_52
.address_size 64
.visible .entry verify(.param .u64 dst, .param .u32 seed) {
 .reg .u64 %p, %o;
 .reg .u32 %i, %s, %v;
 ld.param.u64 %p, [dst];
 ld.param.u32 %s, [seed];
 mov.u32 %i, %tid.x;
 mad.lo.u32 %v, %i, 7919, %s;
 mul.wide.u32 %o, %i, 4;
 add.u64 %p, %p, %o;
 st.global.u32 [%p], %v;
 ret;
}
"""

def run(seconds, done=None):
    if os.name != 'nt' or C.sizeof(C.c_void_p) != 8:
        raise RuntimeError("Windows x64 Python이 필요합니다.")
    cuda = C.WinDLL(os.path.join(os.environ["SystemRoot"], "System32", "nvcuda.dll"))

    def call(name, *args):
        code = getattr(cuda, name)(*args)
        if code:
            message = C.c_char_p()
            cuda.cuGetErrorString(code, C.byref(message))
            raise RuntimeError(f"{name} {code} {message.value!r}")

    call("cuInit", 0)
    dev = C.c_int()
    call("cuDeviceGet", C.byref(dev), 0)
    name = C.create_string_buffer(256)
    call("cuDeviceGetName", name, 256, dev)
    print(name.value.decode(), flush=True)
    ctx, mod, fn = C.c_void_p(), C.c_void_p(), C.c_void_p()
    ptr = C.c_uint64()
    call("cuDevicePrimaryCtxRetain", C.byref(ctx), dev)
    try:
        call("cuCtxSetCurrent", ctx)
        call("cuModuleLoadData", C.byref(mod), C.c_char_p(PTX))
        call("cuModuleGetFunction", C.byref(fn), mod, b"verify")
        output = (C.c_uint32 * 256)()
        call("cuMemAlloc_v2", C.byref(ptr), C.c_size_t(C.sizeof(output)))
        seed = C.c_uint32()
        params = (C.c_void_p * 2)(C.addressof(ptr), C.addressof(seed))
        folder = Path(__file__).resolve().parent.parent / "logs"
        folder.mkdir(exist_ok=True)
        path = folder / ("cuda-" + datetime.datetime.now().strftime("%Y%m%d-%H%M%S-%f") + ".csv")
        print(path, flush=True)
        n = 0
        start = time.monotonic()
        with path.open("x", newline="", encoding="utf-8") as f:
            w = csv.writer(f)
            w.writerow(("time", "sample", "ms", "valid"))
            while time.monotonic() - start < seconds:
                n += 1
                seed.value = n * 104729
                tick = time.monotonic()
                call("cuLaunchKernel", fn, 1, 1, 1, 256, 1, 1, 0, None, params, None)
                call("cuCtxSynchronize")
                call("cuMemcpyDtoH_v2", output, ptr, C.c_size_t(C.sizeof(output)))
                valid = all(v == (i * 7919 + seed.value) & 0xffffffff for i, v in enumerate(output))
                w.writerow((datetime.datetime.now().astimezone().isoformat(), n,
                            round((time.monotonic() - tick) * 1000, 3), int(valid)))
                f.flush()
                if not valid:
                    raise RuntimeError("연산 결과 불일치")
                if done is not None and done.exists():
                    break
                time.sleep(0.2)
        print("CUDA 계산 및 대조 성공", n)
    finally:
        if ptr.value:
            cuda.cuMemFree_v2(ptr)
        if mod.value:
            cuda.cuModuleUnload(mod)
        cuda.cuCtxSetCurrent(None)
        cuda.cuDevicePrimaryCtxRelease_v2(dev)

if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--seconds", type=int, default=60)
    parser.add_argument("--done", type=Path)
    args = parser.parse_args()
    if not 1 <= args.seconds <= 600:
        parser.error("1~600초 사이로 지정하세요.")
    run(args.seconds, args.done)
