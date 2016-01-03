using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour {

    Text title;

    void Awake() {
        title = Items.NewText("PRIME", true,10, TextAnchor.MiddleLeft);
        Items.AddCanvas(title.gameObject, RenderMode.ScreenSpaceCamera);
        title.transform.SetParent(transform,false);
        
    }




}
