using System;
using UnityEngine;

/// <summary>Opens an Inspector-configured website without leaving the current game scene.</summary>
public sealed class OpenWebPageOnClick : MonoBehaviour
{
    [Tooltip("HTTP or HTTPS website to open in the system browser.")]
    public string url;

    public void OpenWebPage()
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri address)
            || (address.Scheme != Uri.UriSchemeHttps && address.Scheme != Uri.UriSchemeHttp))
        {
            Debug.LogWarning("OpenWebPageOnClick: Configure a valid HTTP or HTTPS URL.", this);
            return;
        }

        Application.OpenURL(address.AbsoluteUri);
    }
}
