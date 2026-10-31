using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.UIElements;
//using UIElements = UnityEngine.UIElements;
using Yarn.Unity;

public class ScoreUpdates2 : MonoBehaviour
{

    public GameObject Picture;


    private SpriteRenderer targetRenderer;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
  
        if (Picture != null)
        {
            targetRenderer = Picture.GetComponent<SpriteRenderer>();
            if (targetRenderer == null)
            {
                Debug.LogWarning("Start: No SpriteRenderer found on the Picture GameObject.");
            }
        }
        else
        {
            Debug.LogWarning("Start: Picture GameObject is not assigned.");
        }

    }

    // Update is called once per frame
    void Update()
    {
       
    }



    //[YarnCommand("ShowPicture")]
    public void ShowPicture(string imagePath)
    {
        if (Picture == null)
        {
            Debug.LogWarning("ShowPicture: Picture GameObject is not assigned.");
            return;
        }

        

        Sprite sprite = Resources.Load<Sprite>(imagePath);
        targetRenderer.sprite = sprite;


        if (sprite == null)
        {
            Debug.LogWarning($"ShowPicture: Could not load image from path '{imagePath}'");
            return;
        }

       FitToBox();

        Picture.SetActive(true);
    }

    //[YarnCommand("HidePicture")]
    public void HidePicture()
    {
        if (Picture != null)
            Picture.SetActive(false);
    }

    void FitToBox()
    {
        if (targetRenderer.sprite == null) return;

        // 获取图片原始尺寸
        float spriteWidth = targetRenderer.sprite.bounds.size.x;
        float spriteHeight = targetRenderer.sprite.bounds.size.y;

        // 获取目标矩形尺寸（当前物体scale影响后的大小）
        float targetWidth = transform.localScale.x;
        float targetHeight = transform.localScale.y;

        // 计算缩放比例（铺满：取最大值）
        float scale = Mathf.Max(targetWidth / spriteWidth, targetHeight / spriteHeight);

        targetRenderer.transform.localScale = new Vector3(scale,scale,0);
    }




}

