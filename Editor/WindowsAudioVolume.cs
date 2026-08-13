using System;
using System.Runtime.InteropServices;

namespace EditorSystemVolume
{
	static class WindowsAudioVolume
	{
		private static readonly Guid MMDeviceEnumeratorClsid = new("BCDE0395-E52F-467C-8E3D-C4579291692E");
		private static readonly Guid IMMDeviceEnumeratorIid = new("A95664D2-9614-4F35-A746-DE8DB63617E6");
		private static readonly Guid IAudioSessionManager2Iid = new("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F");
		private static readonly Guid IAudioSessionControl2Iid = new("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d");
		private static readonly Guid ISimpleAudioVolumeIid = new("87CE5498-68D6-44E5-9215-6DA47EF883D8");
		private static Guid _eventContext = Guid.NewGuid();

		private const int ClsctxAll = 23;
		private const int AudioRenderFlow = 0;
		private const int AudioMultimediaRole = 1;
		private const int HResultOk = 0;

		// IMMDeviceEnumerator vtable: IUnknown(0-2), EnumAudioEndpoints(3), GetDefaultAudioEndpoint(4)
		private const int VtableGetDefaultAudioEndpoint = 4;

		// IMMDevice vtable: IUnknown(0-2), Activate(3)
		private const int VtableActivate = 3;

		// IAudioSessionManager2 vtable: IUnknown(0-2), GetAudioSessionControl(3), GetSimpleAudioVolume(4), GetSessionEnumerator(5)
		private const int VtableGetSessionEnumerator = 5;

		// IAudioSessionEnumerator vtable: IUnknown(0-2), GetCount(3), GetSession(4)
		private const int VtableGetCount = 3;
		private const int VtableGetSession = 4;

		// IAudioSessionControl2 vtable: IUnknown(0-2) + IAudioSessionControl(3-11) + GetSessionIdentifier(12) + GetSessionInstanceIdentifier(13) + GetProcessId(14)
		private const int VtableGetProcessId = 14;

		// ISimpleAudioVolume vtable: IUnknown(0-2), SetMasterVolume(3)
		private const int VtableSetMasterVolume = 3;

		// IUnknown vtable
		private const int VtableQueryInterface = 0;
		private const int VtableRelease = 2;

		[DllImport("ole32.dll")]
		private static extern int CoCreateInstance(
			ref Guid classId,
			IntPtr outer,
			int context,
			ref Guid interfaceId,
			out IntPtr instance);

		[UnmanagedFunctionPointer(CallingConvention.StdCall)]
		private delegate int QueryInterfaceFunc(IntPtr self, ref Guid interfaceId, out IntPtr result);

		[UnmanagedFunctionPointer(CallingConvention.StdCall)]
		private delegate uint ReleaseFunc(IntPtr self);

		[UnmanagedFunctionPointer(CallingConvention.StdCall)]
		private delegate int GetDefaultAudioEndpointFunc(IntPtr self, int dataFlow, int role, out IntPtr device);

		[UnmanagedFunctionPointer(CallingConvention.StdCall)]
		private delegate int ActivateFunc(IntPtr self, ref Guid interfaceId, int context, IntPtr activationParams, out IntPtr result);

		[UnmanagedFunctionPointer(CallingConvention.StdCall)]
		private delegate int GetSessionEnumeratorFunc(IntPtr self, out IntPtr sessionList);

		[UnmanagedFunctionPointer(CallingConvention.StdCall)]
		private delegate int GetCountFunc(IntPtr self, out int count);

		[UnmanagedFunctionPointer(CallingConvention.StdCall)]
		private delegate int GetSessionFunc(IntPtr self, int index, out IntPtr session);

		[UnmanagedFunctionPointer(CallingConvention.StdCall)]
		private delegate int GetProcessIdFunc(IntPtr self, out uint processId);

		[UnmanagedFunctionPointer(CallingConvention.StdCall)]
		private delegate int SetMasterVolumeFunc(IntPtr self, float level, ref Guid eventContext);

		public static bool SetVolume(float volume)
		{
			var applied = false;
			IntPtr enumeratorPtr = IntPtr.Zero;
			IntPtr devicePtr = IntPtr.Zero;
			IntPtr sessionManagerPtr = IntPtr.Zero;
			IntPtr sessionEnumeratorPtr = IntPtr.Zero;

			try
			{
				var classId = MMDeviceEnumeratorClsid;
				var interfaceId = IMMDeviceEnumeratorIid;

				var hresult = CoCreateInstance(ref classId, IntPtr.Zero, ClsctxAll, ref interfaceId, out enumeratorPtr);

				if (hresult != HResultOk || enumeratorPtr == IntPtr.Zero)
					return false;

				var getDefaultEndpoint = GetVtableFunc<GetDefaultAudioEndpointFunc>(enumeratorPtr, VtableGetDefaultAudioEndpoint);
				hresult = getDefaultEndpoint(enumeratorPtr, AudioRenderFlow, AudioMultimediaRole, out devicePtr);

				if (hresult != HResultOk || devicePtr == IntPtr.Zero)
					return false;

				var sessionManager2Iid = IAudioSessionManager2Iid;
				var activate = GetVtableFunc<ActivateFunc>(devicePtr, VtableActivate);
				hresult = activate(devicePtr, ref sessionManager2Iid, ClsctxAll, IntPtr.Zero, out sessionManagerPtr);

				if (hresult != HResultOk || sessionManagerPtr == IntPtr.Zero)
					return false;

				var getSessionEnumerator = GetVtableFunc<GetSessionEnumeratorFunc>(sessionManagerPtr, VtableGetSessionEnumerator);
				hresult = getSessionEnumerator(sessionManagerPtr, out sessionEnumeratorPtr);

				if (hresult != HResultOk || sessionEnumeratorPtr == IntPtr.Zero)
					return false;

				var getCount = GetVtableFunc<GetCountFunc>(sessionEnumeratorPtr, VtableGetCount);
				getCount(sessionEnumeratorPtr, out var sessionCount);

				var getSession = GetVtableFunc<GetSessionFunc>(sessionEnumeratorPtr, VtableGetSession);
				var currentProcessId = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;

				for (var i = 0; i < sessionCount; i++)
				{
					getSession(sessionEnumeratorPtr, i, out var sessionPtr);

					if (sessionPtr == IntPtr.Zero)
						continue;

					var sessionControl2Ptr = QueryInterface(sessionPtr, IAudioSessionControl2Iid);

					if (sessionControl2Ptr == IntPtr.Zero)
					{
						ReleasePtr(sessionPtr);
						continue;
					}

					var getProcessId = GetVtableFunc<GetProcessIdFunc>(sessionControl2Ptr, VtableGetProcessId);
					getProcessId(sessionControl2Ptr, out var sessionProcessId);

					if (sessionProcessId == currentProcessId)
					{
						var simpleVolumePtr = QueryInterface(sessionPtr, ISimpleAudioVolumeIid);

						if (simpleVolumePtr != IntPtr.Zero)
						{
							var setMasterVolume = GetVtableFunc<SetMasterVolumeFunc>(simpleVolumePtr, VtableSetMasterVolume);
							setMasterVolume(simpleVolumePtr, volume, ref _eventContext);
							ReleasePtr(simpleVolumePtr);
							applied = true;
						}
					}

					ReleasePtr(sessionControl2Ptr);
					ReleasePtr(sessionPtr);
				}
			}
			catch { }
			finally
			{
				ReleasePtr(sessionEnumeratorPtr);
				ReleasePtr(sessionManagerPtr);
				ReleasePtr(devicePtr);
				ReleasePtr(enumeratorPtr);
			}

			return applied;
		}

		private static TFunc GetVtableFunc<TFunc>(IntPtr comPtr, int methodIndex) where TFunc : Delegate
		{
			var vtable = Marshal.ReadIntPtr(comPtr);
			var methodPtr = Marshal.ReadIntPtr(vtable, methodIndex * IntPtr.Size);

			return Marshal.GetDelegateForFunctionPointer<TFunc>(methodPtr);
		}

		private static IntPtr QueryInterface(IntPtr comPtr, Guid interfaceId)
		{
			var queryInterface = GetVtableFunc<QueryInterfaceFunc>(comPtr, VtableQueryInterface);

			if (queryInterface(comPtr, ref interfaceId, out var result) == HResultOk)
				return result;

			return IntPtr.Zero;
		}

		private static void ReleasePtr(IntPtr comPtr)
		{
			if (comPtr == IntPtr.Zero)
				return;

			var release = GetVtableFunc<ReleaseFunc>(comPtr, VtableRelease);
			release(comPtr);
		}
	}
}
