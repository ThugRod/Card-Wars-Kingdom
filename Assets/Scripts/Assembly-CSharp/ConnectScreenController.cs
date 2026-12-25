using System;
using System.Collections;
using UnityEngine;

public class ConnectScreenController : MonoBehaviour
{
	public UITweenController ShowBusy;

	public UITweenController HideBusy;

	public TermsOfServicePanel TOSPanel;

	public UITexture ChinaScreenTexture;

	public UITexture LoadingLogo;

	private bool IsComplete;

	private bool mPlayerInfoLoading;

	private bool mFirstStepGuestLoginStarted;

	private bool mRealLoginStarted;

	private bool mLoginConfirmed;

	private bool mReadyCheck;

	private bool mUseFacebook;

	private LoginController mloginController;

	public bool IsLogoTweenCompleted;

	private void OnLogingError()
	{
		if (HideBusy != null)
		{
			HideBusy.Play();
		}
		Singleton<SimplePopupController>.Instance.ShowMessage(string.Empty, KFFLocalization.Get("!!SERVER_ERROR_MESSAGE"), RetryLogin, KFFLocalization.Get("!!RETRY"));
	}

	private void RetryLogin()
	{
		Singleton<PlayerInfoScript>.Instance.Login();
	}

	private void OnEnable()
	{
		Singleton<PlayerInfoScript>.Instance.OnLoginFail += OnLogingError;
	}

	private void OnDisable()
	{
		if (Singleton<PlayerInfoScript>.Instance != null)
		{
			Singleton<PlayerInfoScript>.Instance.OnLoginFail -= OnLogingError;
			if (mloginController != null)
			{
				mloginController.OnGuestLogin -= GuestLoginSelected;
			}
		}
	}

	private void OnDestroy()
	{
		try
		{
			LoadingLogo.UnloadTexture();
		}
		catch (Exception)
		{
		}
	}

	public void PreGuestLogin()
	{
		if (HideBusy != null)
		{
			HideBusy.End();
		}
		if (Singleton<PlayerInfoScript>.Instance.HasAuthedBefore)
		{
			mRealLoginStarted = true;
			mLoginConfirmed = true;
		}
		if (ShowBusy != null)
		{
			ShowBusy.Play();
		}
		mFirstStepGuestLoginStarted = true;
	}

	public void LoginPrompt()
	{
		if (HideBusy != null)
		{
			HideBusy.Play();
		}
		LoginController loginController = UnityEngine.Object.FindObjectOfType<LoginController>();
		if (loginController != null)
		{
			loginController.OnGuestLogin += GuestLoginSelected;
			mLoginConfirmed = false;
			loginController.ActivateLoginDialog();
		}
		else
		{
			if (ShowBusy != null)
			{
				ShowBusy.Play();
			}
			Singleton<PlayerInfoScript>.Instance.Login();
			mLoginConfirmed = true;
		}
		mRealLoginStarted = true;
	}

	public void GuestLoginSelected()
	{
		mLoginConfirmed = true;
		mUseFacebook = false;
		if (ShowBusy != null)
		{
			ShowBusy.Play();
		}
	}

	private void Start()
	{
		ChinaScreenTexture.gameObject.SetActive(true);
		LoadingScreenController.LoadLoadingScreenLogo(LoadingLogo);
	}

	private void Update()
	{
		if (IsComplete)
		{
			return;
		}
		if (!mPlayerInfoLoading)
		{
			mPlayerInfoLoading = true;
			StartCoroutine(StartLogin());
		}
		if (ProfileRestore.LoadFailed)
		{
			IsComplete = true;
			ShowRestoreProblem("Your profile couldn't be loaded. Nothing has been changed on the server.");
			return;
		}
		if (!Singleton<PlayerInfoScript>.Instance.IsReady())
		{
			return;
		}
		if (!mFirstStepGuestLoginStarted)
		{
			PreGuestLogin();
		}
		if (!mRealLoginStarted)
		{
			GuestLoginSelected();
		}
		if (!mLoginConfirmed)
		{
			return;
		}
		mReadyCheck = true;
		if (!mReadyCheck)
		{
			return;
		}
		IsComplete = true;
		if (ProfileRestore.Pending)
		{
			// the server only accepts saves from the device a profile is tied to, so find out before the player starts
			Singleton<PlayerInfoScript>.Instance.Save(OnRestoredProfileSaved);
			return;
		}
		Enter();
	}

	private IEnumerator StartLogin()
	{
		PlayerInfoScript player = Singleton<PlayerInfoScript>.Instance;
		if (player.NeedsProfileChoice)
		{
			yield return StartCoroutine(ProfileRestore.ChooseProfile());
			player.ProfileChosen();
		}
		player.Login();
	}

	private void OnRestoredProfileSaved(bool success)
	{
		if (success)
		{
			ProfileRestore.Complete();
			Enter();
		}
		else
		{
			StartCoroutine(MoveProfileHere());
		}
	}

	/// The save was refused, most likely because the profile is tied to the player's earlier device.
	private IEnumerator MoveProfileHere()
	{
		string answer = string.Empty;
		yield return ProfileRestore.RequestMove(delegate(string result)
		{
			answer = result;
		});
		if (answer == "ok")
		{
			Singleton<PlayerInfoScript>.Instance.Save(delegate(bool success)
			{
				if (success)
				{
					OnRestoredProfileSaved(true);
				}
				else
				{
					ShowRestoreProblem("Your profile couldn't be saved. Check your connection and try again.");
				}
			});
		}
		else if (answer == "waiting")
		{
			ShowRestoreProblem("This profile is tied to another device, so the team needs to approve the move. Open a ticket in the Card Wars Kingdom Discord with your User ID, then tap Try Again once it's approved.");
		}
		else
		{
			ShowRestoreProblem("Your profile can't be saved from this device. Check your connection and try again. If this keeps happening, open a ticket in the Card Wars Kingdom Discord with your User ID.");
		}
	}

	private void ShowRestoreProblem(string message)
	{
		if (HideBusy != null)
		{
			HideBusy.Play();
		}
		Singleton<SimplePopupController>.Instance.ShowPrompt("User ID", message, ProfileRestore.Reload, delegate
		{
			ProfileRestore.Abandon();
			ProfileRestore.Reload();
		}, "Try Again", "Go Back");
	}

	private void Enter()
	{
		if (HideBusy != null)
		{
			HideBusy.Play();
		}
		if (Singleton<PlayerInfoScript>.Instance.SaveData.ConfirmedTOSVersion == 0)
		{
			TOSPanel.Show(delegate
			{
				Singleton<PlayerInfoScript>.Instance.SaveData.ConfirmedTOSVersion = 1;
				Proceed();
			});
		}
		else
		{
			Proceed();
		}
	}

	private void Proceed()
	{
		if (!Singleton<TutorialController>.Instance.IsBlockComplete("IntroBattle"))
		{
			// brand new profile
			Singleton<KFFSocialManager>.Instance.ReportAchievement(KFFSocialManager.AchievementIDs.DW_NEWGAME);
			Singleton<PlayerInfoScript>.Instance.SaveData.SetInstalledDate(SessionManager.Instance.theSession.ThePlayer.InstalledDate);
		}
		Singleton<TutorialController>.Instance.RetireTutorials();
		DetachedSingleton<SceneFlowManager>.Instance.LoadFrontEndScene();
	}
}
