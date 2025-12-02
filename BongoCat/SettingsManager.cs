using UnityEngine;

namespace BongoCat;

public class SettingsManager : MonoBehaviour
{
	[SerializeField]
	private PlayerPrefsToggle _catBobbing;

	[SerializeField]
	private PlayerPrefsToggle _snapping;

	[SerializeField]
	private PlayerPrefsToggle _snapCats;

	[SerializeField]
	private PlayerPrefsToggle _lockPosition;

	[SerializeField]
	private ScaleSetting _catScaleSetting;

	[SerializeField]
	private UiScaleSetting _uiScaleSetting;

	[SerializeField]
	private PlayerPrefsToggle _showPlayerNames;

	[SerializeField]
	private PlayerPrefsToggle _scaleAllCats;

	[SerializeField]
	private PlayerPrefsToggle _multiplayerPopups;

	[SerializeField]
	private MainScreenSetting _mainScreenSetting;

	[SerializeField]
	private PlayerPrefsToggle _hideEmotesSetting;

	public static SettingsManager Instance;

	public PlayerPrefsToggle CatBobbing => _catBobbing;

	public PlayerPrefsToggle Snapping => _snapping;

	public PlayerPrefsToggle SnapCats => _snapCats;

	public PlayerPrefsToggle LockPosition => _lockPosition;

	public ScaleSetting CatScaleSetting => _catScaleSetting;

	public UiScaleSetting UIScaleSetting => _uiScaleSetting;

	public PlayerPrefsToggle ShowPlayerNames => _showPlayerNames;

	public PlayerPrefsToggle ScaleAllCats => _scaleAllCats;

	public PlayerPrefsToggle MultiplayerPopups => _multiplayerPopups;

	public MainScreenSetting MainScreenSetting => _mainScreenSetting;

	public PlayerPrefsToggle HideEmotesSetting => _hideEmotesSetting;

	private void Awake()
	{
		if (Instance != null)
		{
			Object.Destroy(this);
		}
		Instance = this;
	}
}
