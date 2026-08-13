using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.Toolbars;
using UnityEngine.UIElements;

namespace EditorSystemVolume
{
	[InitializeOnLoad]
	static class EditorSystemVolumeRestorer
	{
		private const string PrefKey = "EditorSystemVolume_Volume";

		static EditorSystemVolumeRestorer()
		{
			EditorApplication.update += TryRestore;
		}

		private static void TryRestore()
		{
			var volume = EditorPrefs.GetFloat(PrefKey, 1f);
			var applied = PlatformAudioVolume.SetVolume(volume);

			if (applied)
				EditorApplication.update -= TryRestore;
		}
	}


	[Overlay(typeof(SceneView), "editor-system-volume", "Editor System Volume",
		defaultDisplay = true,
		defaultDockZone = DockZone.TopToolbar,
		defaultDockPosition = DockPosition.Top,
		defaultLayout = Layout.HorizontalToolbar)]
	public sealed class EditorSystemVolumeOverlay : ToolbarOverlay
	{
		EditorSystemVolumeOverlay() : base(EditorSystemVolumeElement.Id) { }
	}

	[EditorToolbarElement(EditorSystemVolumeElement.Id, typeof(SceneView))]
	sealed class EditorSystemVolumeElement : VisualElement
	{
		public const string Id = "EditorSystemVolume/Element";

		private const string PrefKey = "EditorSystemVolume_Volume";
		private const string PrefExpanded = "EditorSystemVolume_Expanded";
		private const float ToggleButtonWidth = 38f;
		private const float SliderWidth = 100f;
		private const float ButtonHeight = 20f;

		private bool _expanded;

		EditorSystemVolumeElement()
		{
			style.flexDirection = FlexDirection.Row;
			style.alignItems = Align.Center;

			var volume = EditorPrefs.GetFloat(PrefKey, 1f);
			_expanded = EditorPrefs.GetBool(PrefExpanded, false);

			ApplyVolume(volume);

			var toggleButton = new Button { text = volume.ToString("F2") };
			toggleButton.style.width = ToggleButtonWidth;
			toggleButton.style.height = ButtonHeight;

			var slider = new Slider(0f, 1f) { value = volume };
			slider.style.width = SliderWidth;
			slider.style.display = _expanded ? DisplayStyle.Flex : DisplayStyle.None;

			toggleButton.clicked += () =>
			{
				_expanded = !_expanded;
				EditorPrefs.SetBool(PrefExpanded, _expanded);
				slider.style.display = _expanded ? DisplayStyle.Flex : DisplayStyle.None;
			};

			slider.RegisterValueChangedCallback(changeEvent =>
			{
				ApplyVolume(changeEvent.newValue);
				EditorPrefs.SetFloat(PrefKey, changeEvent.newValue);
				toggleButton.text = changeEvent.newValue.ToString("F2");
			});

			Add(toggleButton);
			Add(slider);
		}

		private static void ApplyVolume(float volume)
		{
			PlatformAudioVolume.SetVolume(volume);
		}
	}
}
