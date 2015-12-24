using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour {

    Text title;

    void Awake() {
        title = Items.NewText2("PRIME", 10, TextAnchor.MiddleLeft);
        Items.AddCanvas(title.gameObject);
        title.transform.SetParent(transform,false);
        
    }




}
