using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace alpsoftservistakip.Helpers
{
    public sealed class CameraDeviceInfo
    {
        public int Index { get; set; }
        public string Name { get; set; }
        public string MonikerName { get; set; }
        public override string ToString() => Name;
    }

    /// <summary>
    /// Saf COM DirectShow P/Invoke ile harici NuGet olmadan canlı webcam akışı ve kare yakalama.
    /// </summary>
    public sealed class DirectShowWebcam : IDisposable
    {
        private static readonly Guid CLSID_SystemDeviceEnum = new Guid("62BE5D10-60EB-11d0-BD3B-00A0C911CE86");
        private static readonly Guid CLSID_VideoInputDeviceCategory = new Guid("860BB310-5D01-11d0-BD3B-00A0C911CE86");
        private static readonly Guid CLSID_FilterGraph = new Guid("e436ebb3-524f-11ce-9f53-0020af0ba770");
        private static readonly Guid CLSID_CaptureGraphBuilder2 = new Guid("BF87B6E1-8C27-11d0-B3F0-00AA003761C5");
        private static readonly Guid CLSID_SampleGrabber = new Guid("C1F400A0-3F08-11d3-9F0B-006008039E37");
        private static readonly Guid CLSID_NullRenderer = new Guid("C1F400A4-3F08-11d3-9F0B-006008039E37");
        private static readonly Guid MEDIATYPE_Video = new Guid("73646976-0000-0010-8000-00AA00389B71");
        private static readonly Guid MEDIASUBTYPE_RGB24 = new Guid("e436eb7d-524f-11ce-9f53-0020af0ba770");
        private static readonly Guid FORMAT_VideoInfo = new Guid("05589f80-c356-11ce-bf01-00aa0055595a");
        private static readonly Guid PIN_CATEGORY_CAPTURE = new Guid("fb6c4281-0353-11d1-905f-0000c0cc16ba");
        private static readonly Guid IID_IBaseFilter = new Guid("56a86895-0ad4-11ce-b03a-0020af0ba770");
        private static readonly Guid IID_IPropertyBag = new Guid("55272A00-42CB-11CE-8135-00AA004BB851");

        private IGraphBuilder _graph;
        private IMediaControl _mediaControl;
        private ISampleGrabber _grabber;
        private IBaseFilter _sourceFilter;
        private IBaseFilter _grabberFilter;
        private IBaseFilter _nullRenderer;
        private GrabberCallback _callback;
        private int _width;
        private int _height;
        private bool _disposed;

        public event Action<BitmapSource> FrameReady;

        public static List<CameraDeviceInfo> GetDevices()
        {
            var list = new List<CameraDeviceInfo>();
            ICreateDevEnum devEnum = null;
            IEnumMoniker enumMoniker = null;
            try
            {
                var devType = Type.GetTypeFromCLSID(CLSID_SystemDeviceEnum);
                devEnum = (ICreateDevEnum)Activator.CreateInstance(devType);
                int hr = devEnum.CreateClassEnumerator(CLSID_VideoInputDeviceCategory, out enumMoniker, 0);
                if (hr != 0 || enumMoniker == null) return list;

                var monikers = new IMoniker[1];
                int idx = 0;
                while (enumMoniker.Next(1, monikers, IntPtr.Zero) == 0 && monikers[0] != null)
                {
                    object bagObj = null;
                    try
                    {
                        var iid = IID_IPropertyBag;
                        monikers[0].BindToStorage(null, null, ref iid, out bagObj);
                        var bag = bagObj as IPropertyBag;
                        object nameVal = null;
                        bag?.Read("FriendlyName", ref nameVal, IntPtr.Zero);
                        string friendly = nameVal?.ToString() ?? $"Kamera #{idx + 1}";
                        monikers[0].GetDisplayName(null, null, out string dispName);
                        list.Add(new CameraDeviceInfo { Index = idx, Name = friendly, MonikerName = dispName });
                        idx++;
                    }
                    catch { }
                    finally
                    {
                        if (bagObj != null) Marshal.ReleaseComObject(bagObj);
                        Marshal.ReleaseComObject(monikers[0]);
                    }
                }
            }
            catch { }
            finally
            {
                if (enumMoniker != null) Marshal.ReleaseComObject(enumMoniker);
                if (devEnum != null) Marshal.ReleaseComObject(devEnum);
            }
            return list;
        }

        public void Start(int cameraIndex)
        {
            Stop();

            _sourceFilter = BindDeviceByIndex(cameraIndex);
            if (_sourceFilter == null)
                throw new InvalidOperationException("Seçilen kamera başlatılamadı.");

            _graph = (IGraphBuilder)Activator.CreateInstance(Type.GetTypeFromCLSID(CLSID_FilterGraph));
            var captureBuilder = (ICaptureGraphBuilder2)Activator.CreateInstance(Type.GetTypeFromCLSID(CLSID_CaptureGraphBuilder2));

            try
            {
                captureBuilder.SetFiltergraph(_graph);

                _grabberFilter = (IBaseFilter)Activator.CreateInstance(Type.GetTypeFromCLSID(CLSID_SampleGrabber));
                _grabber = (ISampleGrabber)_grabberFilter;
                _nullRenderer = (IBaseFilter)Activator.CreateInstance(Type.GetTypeFromCLSID(CLSID_NullRenderer));

                _graph.AddFilter(_sourceFilter, "Video Source");
                _graph.AddFilter(_grabberFilter, "Sample Grabber");
                _graph.AddFilter(_nullRenderer, "Null Renderer");

                var mt = new AMMediaType
                {
                    majorType = MEDIATYPE_Video,
                    subType = MEDIASUBTYPE_RGB24,
                    formatType = FORMAT_VideoInfo
                };
                _grabber.SetMediaType(mt);
                FreeMediaType(mt);

                var cat = PIN_CATEGORY_CAPTURE;
                var med = MEDIATYPE_Video;
                int hr = captureBuilder.RenderStream(ref cat, ref med, _sourceFilter, _grabberFilter, _nullRenderer);
                if (hr < 0)
                    Marshal.ThrowExceptionForHR(hr);

                var connectedMt = new AMMediaType();
                hr = _grabber.GetConnectedMediaType(connectedMt);
                Marshal.ThrowExceptionForHR(hr);
                try
                {
                    var vih = (VideoInfoHeader)Marshal.PtrToStructure(connectedMt.formatPtr, typeof(VideoInfoHeader));
                    _width = vih.BmiHeader.Width;
                    _height = Math.Abs(vih.BmiHeader.Height);
                }
                finally
                {
                    FreeMediaType(connectedMt);
                }

                _callback = new GrabberCallback(OnSampleReceived, _width, _height);
                _grabber.SetBufferSamples(false);
                _grabber.SetOneShot(false);
                _grabber.SetCallback(_callback, 1);

                _mediaControl = (IMediaControl)_graph;
                hr = _mediaControl.Run();
                if (hr < 0)
                    Marshal.ThrowExceptionForHR(hr);
            }
            finally
            {
                Marshal.ReleaseComObject(captureBuilder);
            }
        }

        private void OnSampleReceived(BitmapSource bmp)
        {
            FrameReady?.Invoke(bmp);
        }

        public void Stop()
        {
            try { _mediaControl?.Stop(); } catch { }
            ReleaseCom(ref _mediaControl);
            ReleaseCom(ref _nullRenderer);
            ReleaseCom(ref _grabberFilter);
            _grabber = null;
            ReleaseCom(ref _sourceFilter);
            ReleaseCom(ref _graph);
            _callback = null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
        }

        private static IBaseFilter BindDeviceByIndex(int index)
        {
            ICreateDevEnum devEnum = null;
            IEnumMoniker enumMoniker = null;
            try
            {
                devEnum = (ICreateDevEnum)Activator.CreateInstance(Type.GetTypeFromCLSID(CLSID_SystemDeviceEnum));
                if (devEnum.CreateClassEnumerator(CLSID_VideoInputDeviceCategory, out enumMoniker, 0) != 0 || enumMoniker == null)
                    return null;

                var monikers = new IMoniker[1];
                int cur = 0;
                while (enumMoniker.Next(1, monikers, IntPtr.Zero) == 0 && monikers[0] != null)
                {
                    try
                    {
                        if (cur == index)
                        {
                            var iid = IID_IBaseFilter;
                            monikers[0].BindToObject(null, null, ref iid, out object obj);
                            return obj as IBaseFilter;
                        }
                        cur++;
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(monikers[0]);
                    }
                }
            }
            finally
            {
                if (enumMoniker != null) Marshal.ReleaseComObject(enumMoniker);
                if (devEnum != null) Marshal.ReleaseComObject(devEnum);
            }
            return null;
        }

        private static void ReleaseCom<T>(ref T comObj) where T : class
        {
            if (comObj != null)
            {
                try { Marshal.ReleaseComObject(comObj); } catch { }
                comObj = null;
            }
        }

        private static void FreeMediaType(AMMediaType mt)
        {
            if (mt.formatSize != 0 && mt.formatPtr != IntPtr.Zero)
            {
                Marshal.FreeCoTaskMem(mt.formatPtr);
                mt.formatSize = 0;
                mt.formatPtr = IntPtr.Zero;
            }
            if (mt.unkPtr != IntPtr.Zero)
            {
                Marshal.Release(mt.unkPtr);
                mt.unkPtr = IntPtr.Zero;
            }
        }

        private sealed class GrabberCallback : ISampleGrabberCB
        {
            private readonly Action<BitmapSource> _onFrame;
            private readonly int _w;
            private readonly int _h;
            private int _busy;

            public GrabberCallback(Action<BitmapSource> onFrame, int width, int height)
            {
                _onFrame = onFrame;
                _w = width;
                _h = height;
            }

            public int SampleCB(double sampleTime, IntPtr pSample) => 0;

            public int BufferCB(double sampleTime, IntPtr pBuffer, int bufferLen)
            {
                if (_w <= 0 || _h <= 0 || pBuffer == IntPtr.Zero) return 0;
                if (Interlocked.Exchange(ref _busy, 1) == 1) return 0;

                try
                {
                    int stride = _w * 3;
                    int needed = stride * _h;
                    if (bufferLen < needed) return 0;

                    var raw = new byte[needed];
                    Marshal.Copy(pBuffer, raw, 0, needed);

                    // DirectShow RGB24 bottom-up -> top-down BGR24 flip
                    var flipped = new byte[needed];
                    for (int y = 0; y < _h; y++)
                    {
                        Buffer.BlockCopy(raw, (_h - 1 - y) * stride, flipped, y * stride, stride);
                    }

                    var bmp = BitmapSource.Create(_w, _h, 96, 96, PixelFormats.Bgr24, null, flipped, stride);
                    bmp.Freeze();
                    _onFrame?.Invoke(bmp);
                }
                catch { }
                finally
                {
                    Interlocked.Exchange(ref _busy, 0);
                }
                return 0;
            }
        }

        #region DirectShow COM Interfaces & Structs
        [ComImport, Guid("29840822-5B84-11D0-BD3B-00A0C911CE86"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ICreateDevEnum
        {
            [PreserveSig]
            int CreateClassEnumerator([In, MarshalAs(UnmanagedType.LPStruct)] Guid pType, out IEnumMoniker ppEnumMoniker, int dwFlags);
        }

        [ComImport, Guid("55272A00-42CB-11CE-8135-00AA004BB851"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyBag
        {
            [PreserveSig]
            int Read([In, MarshalAs(UnmanagedType.LPWStr)] string pszPropName, [In, Out, MarshalAs(UnmanagedType.Struct)] ref object pVar, IntPtr pErrorLog);
            [PreserveSig]
            int Write([In, MarshalAs(UnmanagedType.LPWStr)] string pszPropName, [In, MarshalAs(UnmanagedType.Struct)] ref object pVar);
        }

        [ComImport, Guid("56a868a9-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IGraphBuilder
        {
            [PreserveSig] int AddFilter(IBaseFilter pFilter, [MarshalAs(UnmanagedType.LPWStr)] string pName);
            [PreserveSig] int RemoveFilter(IBaseFilter pFilter);
            [PreserveSig] int EnumFilters(out IntPtr ppEnum);
            [PreserveSig] int FindFilterByName([MarshalAs(UnmanagedType.LPWStr)] string pName, out IBaseFilter ppFilter);
            [PreserveSig] int ConnectDirect(IntPtr ppinOut, IntPtr ppinIn, IntPtr pmt);
            [PreserveSig] int Reconnect(IntPtr ppin);
            [PreserveSig] int Disconnect(IntPtr ppin);
            [PreserveSig] int SetDefaultSyncSource();
            [PreserveSig] int Connect(IntPtr ppinOut, IntPtr ppinIn);
            [PreserveSig] int Render(IntPtr ppinOut);
            [PreserveSig] int RenderFile([MarshalAs(UnmanagedType.LPWStr)] string lpcwstrFile, [MarshalAs(UnmanagedType.LPWStr)] string lpcwstrPlayList);
            [PreserveSig] int AddSourceFilter([MarshalAs(UnmanagedType.LPWStr)] string lpcwstrFileName, [MarshalAs(UnmanagedType.LPWStr)] string lpcwstrFilterName, out IBaseFilter ppFilter);
            [PreserveSig] int SetLogFile(IntPtr hFile);
            [PreserveSig] int Abort();
            [PreserveSig] int ShouldOperationContinue();
        }

        [ComImport, Guid("93E5A4E0-2D50-11d2-ABFA-00A0C9C6E38D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ICaptureGraphBuilder2
        {
            [PreserveSig] int SetFiltergraph(IGraphBuilder pfg);
            [PreserveSig] int GetFiltergraph(out IGraphBuilder ppfg);
            [PreserveSig] int SetOutputFileName([In, MarshalAs(UnmanagedType.LPStruct)] Guid pType, [MarshalAs(UnmanagedType.LPWStr)] string lpstrFile, out IBaseFilter ppbf, out IntPtr ppSink);
            [PreserveSig] int FindInterface(IntPtr pCategory, IntPtr pType, IBaseFilter pf, [In, MarshalAs(UnmanagedType.LPStruct)] Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppint);
            [PreserveSig] int RenderStream([In] ref Guid pCategory, [In] ref Guid pType, [MarshalAs(UnmanagedType.IUnknown)] object pSource, IBaseFilter pfCompressor, IBaseFilter pfRenderer);
        }

        [ComImport, Guid("56a86895-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IBaseFilter { }

        [ComImport, Guid("56a868b1-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
        private interface IMediaControl
        {
            [PreserveSig] int Run();
            [PreserveSig] int Pause();
            [PreserveSig] int Stop();
        }

        [ComImport, Guid("6B652FFF-11FE-4fce-92AD-0266B5D7C78F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISampleGrabber
        {
            [PreserveSig] int SetOneShot([MarshalAs(UnmanagedType.Bool)] bool OneShot);
            [PreserveSig] int SetMediaType([In, MarshalAs(UnmanagedType.LPStruct)] AMMediaType pmt);
            [PreserveSig] int GetConnectedMediaType([Out, MarshalAs(UnmanagedType.LPStruct)] AMMediaType pmt);
            [PreserveSig] int SetBufferSamples([MarshalAs(UnmanagedType.Bool)] bool BufferThem);
            [PreserveSig] int GetCurrentBuffer(ref int pBufferSize, IntPtr pBuffer);
            [PreserveSig] int GetCurrentSample(out IntPtr ppSample);
            [PreserveSig] int SetCallback(ISampleGrabberCB pCallback, int WhichMethodToCallback);
        }

        [ComImport, Guid("0579154A-2B53-4994-B0D0-E773148EFF85"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISampleGrabberCB
        {
            [PreserveSig] int SampleCB(double SampleTime, IntPtr pSample);
            [PreserveSig] int BufferCB(double SampleTime, IntPtr pBuffer, int BufferLen);
        }

        [StructLayout(LayoutKind.Sequential)]
        private class AMMediaType
        {
            public Guid majorType;
            public Guid subType;
            [MarshalAs(UnmanagedType.Bool)] public bool fixedSizeSamples;
            [MarshalAs(UnmanagedType.Bool)] public bool temporalCompression;
            public int sampleSize;
            public Guid formatType;
            public IntPtr unkPtr;
            public int formatSize;
            public IntPtr formatPtr;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct VideoInfoHeader
        {
            public RECT SrcRect;
            public RECT TargetRect;
            public int BitRate;
            public int BitErrorRate;
            public long AvgTimePerFrame;
            public BITMAPINFOHEADER BmiHeader;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFOHEADER
        {
            public int Size;
            public int Width;
            public int Height;
            public short Planes;
            public short BitCount;
            public int Compression;
            public int ImageSize;
            public int XPelsPerMeter;
            public int YPelsPerMeter;
            public int ClrUsed;
            public int ClrImportant;
        }
        #endregion
    }
}
