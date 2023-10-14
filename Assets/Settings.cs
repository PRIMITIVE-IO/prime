using UnityEngine;
using UnityStandardAssets.ImageEffects;
using UnityEngine.UI;
using System.Collections.Generic;

public static class Settings {

    // Mode Vars;
    public static bool ExplodeSolve = false;
    public static bool ExplodeTrits = false;
    //  public static bool vrMode = VRDevice.isPresent;
    //  public static bool vrMode = (VRSettings.loadedDevice != VRDeviceType.None);
    public static bool vrMode = false;
    public static bool gear = false;

    // Countdown Vars;
    public static int countDown = 40;
    public static int solveCountDown = 40;
    public static int realCountDown;
    public static int longDMult = 3;
    public static int midDMult = 3;
    public static bool paused = false;
    public static int camCD = 40;
    public static int cycleCD = 80;

    // Scale Vars;
    //public static float globalScale = System.Convert.ToInt16(vrMode) * .008f + System.Convert.ToInt16(!vrMode) * 1f;
    public static float globalScale = .008f;
    public static float varD1 = 15f * Settings.globalScale;
    public static float tritD = 1.5f * Settings.globalScale;

    // Theme;
    public static string Theme;
    public static PrimeEnv primeEnv;
    public static Camera cam;

    // Theme Colors;
    // Generic;
    public static Color background; // camera background;
    public static Color memColor; // structure color for membrane, nucleus;
    public static Color noColor; // fully transparent;

    // OFF;
    public static Color offColor; // off color for trits, wps, and machine models;
    public static Color backOffColor; // off color for backs;
    public static Color outOffColor; // off color for outlines;
    public static Color linkOffColor; // off color for links;

    // Wait;
    public static Color dimColor; // wait color for functions, links;

    // ON;
    public static Color backOnColor; // function back on color;
    public static Color onColor; // on color for links, functions;

    // State;
    public static Color negColor; // neg color for trits;
    public static Color posColor; // pos color for trits;
    public static Color errorColor = Color.red; // errors;

    // Theme Text Vars;
    // Text colors;
    public static Color textOff;
    public static Color mainFontColor;
    public static Color secFontColor;

    // main;
    public static Font mainFont;
    public static Font mainFont2;
    public static Material mainFontMat;
    public static Material mainFontMatO;
    public static float mainSizeMult;

    // secondary;    
    public static Font secFont;
    public static Material secFontMat;
    public static Material secFontMatO;
    public static float secSizeMult;

    // Theme Materials
    public static Material mainMat;
    public static Material backMat;
    public static Material transMat;

    public static void InitMaterials(PrimeEnv passMain) {
        primeEnv = passMain;

        backMat = new Material(primeEnv.mainShader);
        mainMat = new Material(primeEnv.mainShader);
        transMat = new Material(primeEnv.transShader);
    }

    public static void ResetTheme(string passTheme) {
        float oldMult = mainSizeMult;
        float oldMult2 = secSizeMult;

        SetTheme(passTheme, cam);

        float multiplier = mainSizeMult / oldMult;
        float multiplier2 = secSizeMult / oldMult2;

        bool oldActive = primeEnv.CE.gameObject.activeInHierarchy;
        primeEnv.CE.gameObject.SetActive(true);

        // code box / execution timeline;
        if (Theme == "ZION" || Theme == "SKETCH") {
            primeEnv.CE.codeBack.rend.material.color = new Color(0f, 0f, 0f, .15f);
            primeEnv.CE.codeLink.GetComponent<Renderer>().material.color = new Color(0f, 0f, 0f, .05f);

            foreach (Breadcrumbs bC in primeEnv.program.ExecutionStack)
                bC.SetColor(new Color(0f, 0f, 0f, .4f));

        }
        else {
            primeEnv.CE.codeBack.rend.material.color = new Color(1f, 1f, 1f, .15f);
            primeEnv.CE.codeLink.GetComponent<Renderer>().material.color = new Color(1f, 1f, 1f, .15f);

            foreach (Breadcrumbs bC in primeEnv.program.ExecutionStack)
                bC.SetColor(new Color(1f, 1f, 1f, .4f));

        }

        // fonts;
        GameObject[] mainText = GameObject.FindGameObjectsWithTag("TEXTBOX");
        TextBox tempText;
        foreach (GameObject gO in mainText) {
            tempText = gO.GetComponent<TextBox>();
            if (tempText.mainFont) {
                tempText.text.font = mainFont;
                tempText.text.color = mainFontColor;
                tempText.SetFont(System.Convert.ToInt16((float)tempText.text.fontSize * multiplier));
                if (Theme == "ZION") {
                    Outline oL = tempText.gameObject.AddComponent<Outline>();
                    oL.effectColor = Color.black;
                    oL.effectDistance = new Vector2(8f, 8f);
                }
                else if (gO.GetComponent<Outline>())
                    GameObject.Destroy(gO.GetComponent<Outline>());
            }
            else {
                tempText.text.font = secFont;
                tempText.text.color = secFontColor;
                tempText.SetFont(System.Convert.ToInt16((float)tempText.text.fontSize * multiplier2));
            }
        }

        // scale text in Code Editor;
        if (Theme == "L33T")
            primeEnv.CE.codeText.SetFont(System.Convert.ToInt16(14f * secSizeMult * 10f));
        else
            primeEnv.CE.codeText.SetFont(System.Convert.ToInt16(20f * secSizeMult * 10f));

        primeEnv.CE.gameObject.SetActive(oldActive);

        GameObject[] exprLists = GameObject.FindGameObjectsWithTag("EXPRLIST");
        foreach (GameObject gO in exprLists)
            gO.GetComponent<ExprListGC>().ResetColors();

        GameObject[] ioLists = GameObject.FindGameObjectsWithTag("IO");
        foreach (GameObject gO in ioLists)
            gO.GetComponent<IOGC>().ResetColors();

        GameObject[] membraneList = GameObject.FindGameObjectsWithTag("MEMBRANE");
        foreach (GameObject gO in membraneList)
            foreach (Polygon poly in gO.GetComponent<Membrane>().memRing)
                poly.rend.material.color = memColor;

        GameObject[] linkList = GameObject.FindGameObjectsWithTag("LINK");
        foreach (GameObject link in linkList)
            link.GetComponent<Link>().ResetColors();

        GameObject[] tritList = GameObject.FindGameObjectsWithTag("TRIT");
        foreach (GameObject trit in tritList)
            trit.GetComponent<Trit>().ResetColors();

    }

    public static void SetTheme(string passTheme, Camera passCam) {
        Theme = passTheme;
        cam = passCam;
        Material skyBox = null;

        Bloom bloom = (Bloom)cam.transform.GetComponent<Bloom>();
        float reds;
        float greens;
        float blues;

        noColor = new Color(0f, 0f, 0f, 0f);
        cam.allowHDR = false;
        QualitySettings.antiAliasing = 8;
        if (Theme == "TRON" && !vrMode) {
            cam.allowHDR = true;
            bloom.enabled = true;
            QualitySettings.antiAliasing = 0;
        }

        switch (Theme) {
            case "PRIME":
                skyBox = primeEnv.greyBlueprint;

                reds = 230f;
                greens = 250f;
                blues = 255f;

                background = new Color(reds * 0f / 255f, greens * 0f / 255f, blues * 0f / 255f);
                memColor = new Color(reds * .3f / 255f, greens * .3f / 255f, blues * .3f / 255f);

                offColor = new Color(reds * .25f / 255f, greens * .25f / 255f, blues * .25f / 255f);
                backOffColor = new Color(reds * .5f / 255f, greens * .5f / 255f, blues * .5f / 255f);
                linkOffColor = new Color(reds * .35f / 255f, greens * .35f / 255f, blues * .35f / 255f);

                dimColor = new Color(reds * .4f / 255f, greens * .4f / 255f, blues * .4f / 255f);

                onColor = new Color(reds / 255f, greens / 255f, blues / 255f);
                backOnColor = new Color(reds * .8f / 255f, greens * .8f / 255f, blues * .8f / 255f);

                negColor = new Color(255f / 255f, 150f / 255f, 150f / 255f);
                posColor = new Color(200f / 255f, 200f / 255f, 255f / 255f);

                mainFont = (Font)Resources.Load("Fonts/ROBOTO-THIN");
                mainFontColor = new Color(60f / 255f, 150f / 255f, 170f / 255f);

                mainSizeMult = 1f;
                textOff = new Color(200f / 255f, 200f / 255f, 230f / 255f);

                secFont = (Font)Resources.Load("Fonts/ROBOTO-THIN");
                secFontColor = new Color(60f / 255f, 150f / 255f, 170f / 255f);

                secSizeMult = 1f;
                break;

            case "BLUEPRINT":
                // Blueprints;
                reds = 210f;
                greens = 210f;
                blues = 255f;

                background = new Color(reds * .8f / 255f, greens * .85f / 255f, blues / 255f);
                memColor = new Color(reds * .57f / 255f, greens * .57f / 255f, blues * .62f / 255f);

                offColor = new Color(reds * .56f / 255f, greens * .56f / 255f, blues * .8f / 255f);
                backOffColor = new Color(reds * .72f / 255f, greens * .72f / 255f, blues * .9f / 255f);
                linkOffColor = new Color(reds * .62f / 255f, greens * .62f / 255f, blues * .95f / 255f);

                dimColor = new Color(reds * .76f / 255f, greens * .8f / 255f, blues / 255f);

                onColor = new Color(reds * 1.15f / 255f, greens * 1.15f / 255f, blues / 255f);
                backOnColor = new Color(reds * .64f / 255f, greens * .875f / 255f, blues * .8f / 255f);

                negColor = new Color(255f / 255f, 150f / 255f, 150f / 255f);
                posColor = new Color(220f / 255f, 220f / 255f, 255f / 255f);

                mainFont = (Font)Resources.Load("Fonts/FFF_TUSJ");
                mainFontColor = Color.white;

                mainSizeMult = 1f;
                textOff = Color.black;

                secFont = (Font)Resources.Load("Fonts/Y14.5M-2009");
                secFontColor = Color.black;

                secSizeMult = 1.3f;


                break;
            case "ZION":
                // "this is Zion! And we are not afraid!"
                skyBox = primeEnv.whiteBlueprint;

                reds = 255f;
                greens = 255f;
                blues = 255f;

                background = new Color(reds * .96f / 255f, greens * .96f / 255f, blues * .96f / 255f);
                memColor = new Color(reds * .7f / 255f, greens * .7f / 255f, blues * .7f / 255f);

                noColor = new Color(1f, 1f, 1f, 0f);

                offColor = new Color(reds * .05f / 255f, greens * .05f / 255f, blues * .05f / 255f);
                backOffColor = new Color(reds * .7f / 255f, greens * .7f / 255f, blues * .7f / 255f);
                linkOffColor = new Color(reds * .84f / 255f, greens * .84f / 255f, blues * .84f / 255f);

                dimColor = new Color(reds * .9f / 255f, greens * .9f / 255f, blues * .9f / 255f);

                onColor = Color.black;
                backOnColor = new Color(reds / 255f, greens / 255f, blues / 255f);

                negColor = new Color(255f / 255f, 150f / 255f, 150f / 255f);
                posColor = new Color(1f, 1f, 1f);

                mainFont = (Font)Resources.Load("Fonts/JLSDATAGOTHICR_NC");
                mainFontColor = Color.white;
                mainSizeMult = 1f;

                textOff = new Color(reds * .1f / 255f, greens * .1f / 255f, blues * .1f / 255f);

                secFont = (Font)Resources.Load("Fonts/JLSDATAGOTHICR_NC");
                secFontColor = Color.black;
                secSizeMult = 1f;

                break;
            case "TRON":
                // "I tried to picture clusters of information as they moved through the computer..."
                skyBox = primeEnv.blueBlueprint;

                reds = 170f;
                greens = 200f;
                blues = 255f;

                background = new Color(reds * 0f / 255f, greens * .125f / 255f, blues * .33f / 255f);
                memColor = new Color(reds * .3f / 255f, greens * .3f / 255f, blues * .3f / 255f);

                offColor = new Color(reds * .25f / 255f, greens * .25f / 255f, blues * .25f / 255f);
                backOffColor = new Color(reds * .35f / 255f, greens * .35f / 255f, blues * .5f / 255f);
                linkOffColor = new Color(reds * .12f / 255f, greens * .35f / 255f, blues * .5f / 255f);

                dimColor = new Color(reds * .24f / 255f, greens * .24f / 255f, blues * .4f / 255f);

                onColor = new Color(reds / 255f, greens / 255f, blues / 255f);
                backOnColor = new Color(reds * .8f / 255f, greens * .8f / 255f, blues * .8f / 255f);

                negColor = new Color(255f / 255f, 150f / 255f, 150f / 255f);
                posColor = new Color(200f / 255f, 200f / 255f, 255f / 255f);

                mainFont = (Font)Resources.Load("Fonts/FLYNN");
                mainFontColor = new Color(60f / 255f, 150f / 255f, 170f / 255f);

                mainSizeMult = 1f;
                textOff = new Color(200f / 255f, 200f / 255f, 230f / 255f);

                secFont = (Font)Resources.Load("Fonts/FRAMD");
                secFontColor = new Color(60f / 255f, 150f / 255f, 170f / 255f);

                secSizeMult = 1f;
                break;

            case "SKETCH":
                // scratch...;          
                background = new Color(250f / 255f, 240f / 255f, 200f / 255f);
                memColor = new Color(250f / 255f, 240f / 255f, 200f / 255f);

                offColor = new Color(140f * .5f / 255f, 140f * .5f / 255f, 140f * .5f / 255f);
                backOffColor = new Color(170f * .5f / 255f, 170f * .5f / 255f, 170f * .5f / 255f);
                linkOffColor = new Color(170f / 255f, 170f / 255f, 170f / 255f);

                dimColor = new Color(170f * .4f / 255f, 170f * .4f / 255f, 170f * .4f / 255f);

                onColor = Color.black;
                backOnColor = new Color(230f / 255f, 220f / 255f, 170f / 255f);

                negColor = new Color(255f / 255f, 150f / 255f, 150f / 255f);
                posColor = Color.white;

                mainFont = (Font)Resources.Load("Fonts/DANIEL");
                mainFontColor = Color.black;
                mainSizeMult = 1f;
                textOff = Color.black;

                secFont = (Font)Resources.Load("Fonts/ADOBE GARAMOND PRO REGULAR");
                secFontColor = Color.black;
                secSizeMult = 1f;

                break;
            case "L33T":
                // h4ck3r;
                skyBox = primeEnv.blackBlueprint;

                reds = 0f;
                greens = 255f;
                blues = 0f;

                background = Color.black;
                memColor = new Color(reds / 255f, greens * .35f / 255f, blues / 255f);

                offColor = new Color(reds * .8f / 255f, greens * .8f / 255f, blues * .8f / 255f);
                backOffColor = new Color(reds * .6f / 255f, greens * .6f / 255f, blues * .6f / 255f);
                linkOffColor = new Color(reds / 255f, greens * .94f / 255f, blues / 255f);

                dimColor = new Color(reds / 255f, greens / 255f, blues / 255f, .4f);

                onColor = Color.yellow;
                backOnColor = Color.yellow;

                negColor = Color.red;
                posColor = Color.yellow;

                mainFont = (Font)Resources.Load("Fonts/JLSSPACEGOTHICR_NC");
                mainFontColor = Color.green;

                mainSizeMult = 1f;
                textOff = new Color(reds * .1f / 255f, greens * .1f / 255f, blues * .1f / 255f);

                secFont = (Font)Resources.Load("Fonts/CODERS_CRUX");
                secFontColor = new Color(0f, 130f, 0f);
                secSizeMult = 2f;

                break;
            default:
                break;
        }

        outOffColor = new Color(backOffColor.r * .9f, backOffColor.g * .9f, backOffColor.b * .9f);

        mainFontMat = primeEnv.mainFontMat;
        cam.backgroundColor = background;
        cam.transform.GetComponent<Skybox>().enabled = (skyBox != null);
        cam.transform.GetComponent<Skybox>().material = skyBox;


        //  if (VIVE)
        //    primeEnv.CameraRig.transform.GetChild(0).GetComponent<Camera>().backgroundColor = background;

    }

    public static void SetPause() {
        paused = !paused;
        if (paused)
            Time.timeScale = 0f;
        else
            Time.timeScale = 1f;
    }

}
