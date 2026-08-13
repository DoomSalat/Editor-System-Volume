namespace EditorSystemVolume
{
	static class PlatformAudioVolume
	{
		public static bool SetVolume(float volume)
		{
#if UNITY_EDITOR_WIN
			return WindowsAudioVolume.SetVolume(volume);
#elif UNITY_EDITOR_OSX
			return MacOSAudioVolume.SetVolume(volume);
#elif UNITY_EDITOR_LINUX
			return LinuxAudioVolume.SetVolume(volume);
#else
			return false;
#endif
		}
	}
}
