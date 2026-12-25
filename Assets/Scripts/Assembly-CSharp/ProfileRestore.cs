using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using MiniJSON;
using UnityEngine;
using UnityEngine.Networking;

/// Lets a player bring an existing profile onto this install: found by the server if it is sure whose it is, otherwise by entering its User ID.
/// An entered ID is always checked against the server first, because logging in with an unknown ID creates a new player.
public static class ProfileRestore
{
	private const string PENDING_KEY = "profileRestorePending";

	private const int MAX_ID_LENGTH = 64;

	private const int CHECK_TIMEOUT_SECS = 20;

	private const int MATCH_TIMEOUT_SECS = 10;

	/// Set when a profile that is known to exist could not be loaded. Nothing may be saved in that state.
	public static bool LoadFailed { get; private set; }

	/// True from the moment an ID is accepted until its profile has loaded and saved once on this install.
	public static bool Pending
	{
		get
		{
			string pending = PlayerPrefs.GetString(PENDING_KEY);
			return pending.Length > 0 && pending == Singleton<PlayerInfoScript>.Instance.SaveData.PlayerName;
		}
	}

	public static void Complete()
	{
		PlayerPrefs.DeleteKey(PENDING_KEY);
		PlayerPrefs.Save();
	}

	public static void ReportLoadFailed()
	{
		LoadFailed = true;
	}

	/// Forgets the ID that didn't work, so the next start asks again.
	public static void Abandon()
	{
		PlayerPrefs.DeleteKey(PENDING_KEY);
		PlayerInfoScript.ResetPlayerName();
		PlayerPrefs.Save();
	}

	public static void Reload()
	{
		LoadFailed = false;
		SessionManager.Instance.theSession.ReloadGame();
	}

	public static string CleanID(string text)
	{
		string id = Regex.Replace(text ?? string.Empty, "\\s", string.Empty);
		Guid guid;
		if (Guid.TryParseExact(id, "D", out guid))
		{
			// phone keyboards like to capitalise the first letter
			return guid.ToString();
		}
		return id;
	}

	public static bool LooksLikeID(string id)
	{
		return Regex.IsMatch(id, "^[A-Za-z0-9_-]{8," + MAX_ID_LENGTH + "}$");
	}

	/// First launch: start fresh, or bring a profile over. Returns once one of the two has happened.
	public static IEnumerator ChooseProfile()
	{
		Dictionary<string, object> match = null;
		Singleton<BusyIconPanelController>.Instance.Show();
		yield return Ask("account/findProfile/", null, delegate(Dictionary<string, object> answer)
		{
			match = answer;
		});
		Singleton<BusyIconPanelController>.Instance.Hide();
		string matchID = TFUtils.LoadString(match, "player_id", string.Empty);
		string matchName = NGUIText.StripSymbols(TFUtils.LoadString(match, "name", string.Empty)).Trim();
		if (LooksLikeID(matchID) && matchName.Length > 0)
		{
			bool choosing = true;
			bool isMine = false;
			Singleton<SimplePopupController>.Instance.ShowPrompt("Welcome back!", "We found a profile from this device: " + matchName + ", rank " + TFUtils.LoadInt(match, "rank", 1) + ". Is this you?", delegate
			{
				isMine = true;
				choosing = false;
			}, delegate
			{
				choosing = false;
			}, "That's Me", "Not Me");
			while (choosing)
			{
				yield return null;
			}
			yield return null;
			if (isMine)
			{
				Accept(matchID);
				yield break;
			}
		}
		while (true)
		{
			bool open = true;
			bool startNew = false;
			Singleton<SimplePopupController>.Instance.ShowPrompt("Welcome!", "Have you played Card Wars Kingdom before? Enter your User ID to bring your profile over. If you don't have it, open a ticket in the Card Wars Kingdom Discord.", delegate
			{
				startNew = true;
				open = false;
			}, delegate
			{
				open = false;
			}, "New Player", "I Have an ID");
			while (open)
			{
				yield return null;
			}
			yield return null;
			if (startNew)
			{
				PlayerInfoScript.SavePlayerName();
				yield break;
			}
			bool accepted = false;
			IEnumerator entry = EnterID(delegate
			{
				accepted = true;
			});
			while (entry.MoveNext())
			{
				yield return entry.Current;
			}
			if (accepted)
			{
				yield break;
			}
		}
	}

	/// Asks for a User ID until one is found or the player cancels. onAccepted runs only when the ID is now this install's profile.
	public static IEnumerator EnterID(Action onAccepted)
	{
		string clipboard = CleanID(GUIUtility.systemCopyBuffer);
		Guid unused;
		string text = (Guid.TryParse(clipboard, out unused) && clipboard != Singleton<PlayerInfoScript>.Instance.SaveData.PlayerName) ? clipboard : string.Empty;
		while (true)
		{
			bool open = true;
			bool cancelled = false;
			Singleton<SimplePopupController>.Instance.ShowInput("Enter your User ID", text, MAX_ID_LENGTH, delegate
			{
				text = Singleton<SimplePopupController>.Instance.InputObject.value;
				open = false;
			}, delegate
			{
				cancelled = true;
				open = false;
			});
			while (open)
			{
				yield return null;
			}
			yield return null;
			if (cancelled)
			{
				yield break;
			}
			string id = CleanID(text);
			string problem;
			if (!LooksLikeID(id))
			{
				problem = "That doesn't look like a User ID. Copy it from Settings > Account in the older version, then paste it here.";
			}
			else
			{
				Singleton<BusyIconPanelController>.Instance.Show();
				long code;
				using (UnityWebRequest request = BuildCheck(id))
				{
					yield return request.SendWebRequest();
					code = request.responseCode;
				}
				Singleton<BusyIconPanelController>.Instance.Hide();
				if (code == 200)
				{
					Accept(id);
					onAccepted();
					yield break;
				}
				problem = ((code != 404 && code != 400) ? "Couldn't reach the server to check your User ID. Check your connection and try again." : "No profile was found with that User ID. Check it and try again.");
			}
			open = true;
			Singleton<SimplePopupController>.Instance.ShowMessage("User ID", problem, delegate
			{
				open = false;
			});
			while (open)
			{
				yield return null;
			}
			yield return null;
		}
	}

	/// Asks for this profile to be moved to this device. The answer is "ok", "waiting" (the team has to approve it), "unknown" or empty if there was none.
	public static IEnumerator RequestMove(Action<string> onAnswer)
	{
		yield return Ask("account/moveProfile/", Singleton<PlayerInfoScript>.Instance.SaveData.PlayerName, delegate(Dictionary<string, object> answer)
		{
			onAnswer(TFUtils.LoadString(answer, "result", string.Empty));
		});
	}

	/// Always answers, with an empty dictionary if the server can't be reached or doesn't know the question.
	private static IEnumerator Ask(string address, string id, Action<Dictionary<string, object>> onAnswer)
	{
		Dictionary<string, object> answer = null;
		using (UnityWebRequest request = new UnityWebRequest(SQSettings.SERVER_URL + address, UnityWebRequest.kHttpVerbPOST))
		{
			request.downloadHandler = new DownloadHandlerBuffer();
			request.timeout = MATCH_TIMEOUT_SECS;
			SetHeaders(request);
			request.SetRequestHeader("x-nick-description", TFUtils.DeviceNameHeader);
			if (id != null)
			{
				request.SetRequestHeader("player-id", id);
			}
			yield return request.SendWebRequest();
			if (request.responseCode == 200)
			{
				try
				{
					answer = Json.Deserialize(request.downloadHandler.text) as Dictionary<string, object>;
				}
				catch (Exception e)
				{
					Debug.LogWarning("Unreadable answer from " + address + ": " + e.Message);
				}
			}
		}
		onAnswer(answer ?? new Dictionary<string, object>());
	}

	private static UnityWebRequest BuildCheck(string id)
	{
		UnityWebRequest request = UnityWebRequest.Get(SQSettings.SERVER_URL + "persist/" + id + "/game");
		request.timeout = CHECK_TIMEOUT_SECS;
		request.SetRequestHeader("player-id", id);
		SetHeaders(request);
		return request;
	}

	private static void SetHeaders(UnityWebRequest request)
	{
		request.SetRequestHeader("version", Application.version);
		request.SetRequestHeader("platform", Application.platform.ToString());
		request.SetRequestHeader("User-Agent", "Innertube Explorer v0.1");
		request.SetRequestHeader("Age", DateTime.UtcNow.UnixTimestamp().ToString("X"));
	}

	private static void Accept(string id)
	{
		PlayerInfoScript.ResetPlayerName();
		Singleton<PlayerInfoScript>.Instance.SaveData.PlayerName = id;
		PlayerPrefs.SetString(PENDING_KEY, id);
		PlayerInfoScript.SavePlayerName();
	}
}
