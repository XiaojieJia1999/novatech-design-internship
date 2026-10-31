using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
public static class PreviewHRCertificates
{
    public static string Execute()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/HRDepartment.unity");
        try
        {
            var c = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<HREndingCertificateController>(true)).Single();
            string folder = Path.GetFullPath("Temp/HRModuleCertificatesVisual");
            c.servicesPanel.SetActive(true);
            c.certificatePanel.SetActive(false);
            foreach(var m in c.moduleCertificates) { m.statusText.text = "Ready to collect"; m.actionText.text = "Collect"; }
            ProductIllustratedPanelValidationUtility.Capture(scene, c.servicesPanel.transform, Path.Combine(folder,"services.png"));
            c.servicesPanel.SetActive(false);
            c.certificatePanel.SetActive(true);
            c.certificateCanvasGroup.alpha = 1;
            c.certificateCanvasGroup.interactable = true;
            c.certificateCanvasGroup.blocksRaycasts = true;
            c.recipientNameText.text = "Alex Morgan";
            string originalTitle=c.certificateTitleText.text, originalBody=c.certificateBodyText.text, originalRecognition=c.recognitionText.text;
            foreach(var m in c.moduleCertificates)
            {
                c.certificateTitleText.text=m.certificateTitle;
                c.certificateBodyText.text=m.certificateBody;
                c.recognitionText.text=m.recognitionText;
                c.moduleBadgeImage.sprite=m.badgeSprite;
                c.moduleBadgeImage.gameObject.SetActive(true);
                ProductIllustratedPanelValidationUtility.Capture(scene, c.certificatePanel.transform, Path.Combine(folder,m.moduleId+".png"), refresh: () => {
                    foreach(var t in new[]{c.certificateTitleText,c.certificateBodyText,c.recognitionText}) {
                        t.ForceMeshUpdate(true);
                        if(t.isTextOverflowing) throw new InvalidOperationException(m.moduleId+" overflow: "+t.name+" rect="+t.rectTransform.rect+" preferred="+t.preferredWidth+","+t.preferredHeight);
                    }
                });
            }
            c.certificateTitleText.text=originalTitle;c.certificateBodyText.text=originalBody;c.recognitionText.text=originalRecognition;
            c.moduleBadgeImage.gameObject.SetActive(false);
            ProductIllustratedPanelValidationUtility.Capture(scene, c.certificatePanel.transform, Path.Combine(folder,"final.png"));
            return "Saved services, four module certificates, and final certificate to "+folder+". All module certificate text fits.";
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
