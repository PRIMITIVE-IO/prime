using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour {

    Text title;
    Text theme;
    Text load;
    Text IPS;

    Text currTheme;
    Text currFile;
    public Text currIPS;

    void Start() {
        Vector3 upperLeft = new Vector2(-700f, 360f);
        Main main = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>();
        title = Items.NewText("P   R   I   M   E", true, 20, TextAnchor.MiddleLeft);
        title.font = (Font)Resources.Load("Fonts/JLSDATAGOTHICR_NC");
        Color greyColor = new Color(.4f, .4f, .4f, .5f);
        title.color = greyColor;

        title.transform.SetParent(transform, false);
        title.transform.localEulerAngles = Vector3.zero;
        title.transform.localScale = new Vector3(.2f, .2f, .2f);
        title.transform.localPosition = upperLeft;


        theme = Items.NewText("Theme:", false, 20, TextAnchor.MiddleLeft);
        theme.color = greyColor;

        theme.transform.SetParent(transform, false);
        theme.transform.localEulerAngles = Vector3.zero;
        theme.transform.localScale = new Vector3(.1f, .1f, .1f);
        theme.transform.localPosition = new Vector2(upperLeft.x, upperLeft.y - 35f - 10f);

        float H = 13f;
        float W = 85f;
        float th = .3f;

        Vector3[] verts = new Vector3[4];
        verts[0] = new Vector3(0f, 0f, H * .5f);
        verts[1] = new Vector3(W, 0f, H * .5f);
        verts[2] = new Vector3(W, 0f, -H * .5f);
        verts[3] = new Vector3(0f, 0f, -H * .5f);

        Polygon currThemeBox = Items.NewPoly(false);
        currThemeBox.DrawLine(verts, th, true);
        currThemeBox.transform.SetParent(transform);
        currThemeBox.transform.Rotate(Vector3.right * 90f);
        currThemeBox.transform.localPosition = new Vector3(theme.transform.localPosition.x+70f, theme.transform.localPosition.y, theme.transform.localPosition.z);
        currThemeBox.rend.material.color = new Color(.8f,.8f,.8f,.3f);

        currTheme = Items.NewText(Settings.Theme, true, 20, TextAnchor.MiddleLeft);

        currTheme.transform.SetParent(transform, false);
        currTheme.transform.localEulerAngles = Vector3.zero;
        currTheme.transform.localScale = new Vector3(.1f, .1f, .1f);
        currTheme.transform.localPosition = new Vector2(theme.transform.localPosition.x + 80f, theme.transform.localPosition.y);

        load = Items.NewText("Load:", false, 20, TextAnchor.MiddleLeft);
        load.color = greyColor;

        load.transform.SetParent(transform, false);
        load.transform.localEulerAngles = Vector3.zero;
        load.transform.localScale = new Vector3(.1f, .1f, .1f);
        load.transform.localPosition = new Vector2(upperLeft.x, upperLeft.y - 35f * 2f - 10f);

        currFile = Items.NewText(main.parseFile, false, 20, TextAnchor.MiddleLeft);
        currFile.color = greyColor;

        currFile.transform.SetParent(transform, false);
        currFile.transform.localEulerAngles = Vector3.zero;
        currFile.transform.localScale = new Vector3(.1f, .1f, .1f);
        currFile.transform.localPosition = new Vector2(load.transform.localPosition.x + 80f, load.transform.localPosition.y);

        IPS = Items.NewText("IPS:", false, 20, TextAnchor.MiddleLeft);
        IPS.color = greyColor;

        IPS.transform.SetParent(transform, false);
        IPS.transform.localEulerAngles = Vector3.zero;
        IPS.transform.localScale = new Vector3(.1f, .1f, .1f);
        IPS.transform.localPosition = new Vector2(upperLeft.x, upperLeft.y - 35f * 3f - 10f);

        currIPS = Items.NewText(Settings.realCountDown.ToString(), false, 20, TextAnchor.MiddleLeft);
        currIPS.color = greyColor;

        currIPS.transform.SetParent(transform, false);
        currIPS.transform.localEulerAngles = Vector3.zero;
        currIPS.transform.localScale = new Vector3(.1f, .1f, .1f);
        currIPS.transform.localPosition = new Vector2(IPS.transform.localPosition.x + 80f, IPS.transform.localPosition.y);

    }






}
