using UnityEngine;
using UnityStandardAssets.ImageEffects;
using UnityEngine.UI;
using UnityEngine.VR;

public static class Settings {

    // Mode Vars;
    public static bool ExplodeSolve = false;
    public static bool ExplodeTrits = false;
    //  public static bool vrMode = VRDevice.isPresent;
    public static bool vrMode = (VRSettings.loadedDevice != VRDeviceType.None);

    // Countdown Vars;
    public static int countDown = 40;
    public static int realCountDown;
    public static int longDMult = 3;
    public static int midDMult = 3;
    public static bool paused = false;
    public static int camCD = 40;
    public static int cycleCD = 80;

    // Scale Vars;
    public static float globalScale = System.Convert.ToInt16(vrMode) * .008f + System.Convert.ToInt16(!vrMode) * 1f;
    public static float varD1 = 15f * Settings.globalScale;
    public static float tritD = 3f * Settings.globalScale;

    // Theme;
    public static string Theme;
    public static Main main;
    public static Camera cam;

    // Theme Colors;
    public static Color background;
    public static Color backColor;

    public static Color noColor;
    public static Color offColor;
    public static Color offColor2;
    public static Color dimColor;
    public static Color dimColor2;
    public static Color onColor;

    public static Color negColor;
    public static Color posColor;

    public static Color linkOffColor;
    public static Color memColor;

    public static Color errorColor = Color.red;

    // Theme Text Vars;
    public static Font mainFont;
    public static Font mainFont2;
    public static Material mainFontMat;
    public static Material mainFontMatO;
    public static float mainSizeMult;
    public static Color textOff;
    public static Color mainFontColor;
    public static Color secFontColor;

    public static Font secFont;
    public static Material secFontMat;
    public static Material secFontMatO;
    public static float secSizeMult;

    // Theme Materials
    public static Material mainMat;
    public static Material backMat;
    public static Material toonMat;
    public static Material transMat;
    public static Material unlitMat;

    public static void InitMaterials(Main passMain) {
        main = passMain;

        backMat = new Material(main.mainShaderO);
        mainMat = new Material(main.mainShaderO);
        unlitMat = new Material(main.unlitShader);
        transMat = new Material(main.transShader);
    }

    public static void ResetTheme(string passTheme) {
        float oldMult = mainSizeMult;
        float oldMult2 = secSizeMult;

        SetTheme(passTheme, cam);

        float multiplier = mainSizeMult / oldMult;
        float multiplier2 = secSizeMult / oldMult2;

        bool oldActive = main.CE.gameObject.activeInHierarchy;
        main.CE.gameObject.SetActive(true);

        if (Theme == "ZION" || Theme == "SKETCH") {
            main.CE.codeBack.rend.material.color = new Color(0f, 0f, 0f, .15f);
            main.CE.codeLink.GetComponent<Renderer>().material.color = new Color(0f, 0f, 0f, .05f);

            foreach (Breadcrumbs bC in main.ExecutionStack)
                bC.SetColor(new Color(0f, 0f, 0f, .4f));

        }
        else {
            main.CE.codeBack.rend.material.color = new Color(1f, 1f, 1f, .15f);
            main.CE.codeLink.GetComponent<Renderer>().material.color = new Color(1f, 1f, 1f, .15f);

            foreach (Breadcrumbs bC in main.ExecutionStack)
                bC.SetColor(new Color(1f, 1f, 1f, .4f));

        }

        GameObject[] mainText = GameObject.FindGameObjectsWithTag("MAINTEXT");
        Text tempText;
        foreach (GameObject gO in mainText) {
            tempText = gO.GetComponent<Text>();
            tempText.font = mainFont;
            tempText.color = mainFontColor;
            tempText.fontSize = System.Convert.ToInt16((float)tempText.fontSize * multiplier);
            if (Theme == "ZION") {
                Outline oL = tempText.gameObject.AddComponent<Outline>();
                oL.effectColor = Color.black;
                oL.effectDistance = new Vector2(8f, 8f);
            }
            else if (gO.GetComponent<Outline>())
                GameObject.Destroy(gO.GetComponent<Outline>());
        }

        GameObject[] secText = GameObject.FindGameObjectsWithTag("SECTEXT");
        foreach (GameObject gO in secText) {
            tempText = gO.GetComponent<Text>();
            tempText.font = secFont;
            tempText.color = secFontColor;
            tempText.fontSize = System.Convert.ToInt16((float)tempText.fontSize * multiplier2);
        }

        if (Theme == "L33T")
            main.CE.codeText.fontSize = System.Convert.ToInt16(14f * secSizeMult * 10f);
        else
            main.CE.codeText.fontSize = System.Convert.ToInt16(20f * secSizeMult * 10f);
        main.CE.gameObject.SetActive(oldActive);

        Link tempLink;
        GameObject[] allLinks = GameObject.FindGameObjectsWithTag("LINK");
        foreach (GameObject gO in allLinks) {
            tempLink = gO.GetComponent<Link>();
            tempLink.colorList = new Color[5] { noColor, linkOffColor, onColor, dimColor2, errorColor };
            tempLink.StartCoroutine(tempLink.SetState(tempLink.state, 0));
            if (!tempLink.gameObject.activeInHierarchy)
                tempLink.reset = true;
        }

        Function tempF;
        DataVec tempDV;
        GameObject[] allFunctions = GameObject.FindGameObjectsWithTag("FUNCT");
        foreach (GameObject gO in allFunctions) {
            tempF = gO.GetComponent<Function>();
            tempF.outlineColorList = new Color[5] { noColor, offColor2, onColor, dimColor2, errorColor };
            tempF.backColorList = new Color[5] { noColor, offColor2, backColor, dimColor2, errorColor };
            tempF.machColorList = new Color[5] { noColor, offColor, backColor, dimColor2, errorColor };
            tempF.StartCoroutine(tempF.SetState(tempF.state, 0));
            foreach (Renderer rend in tempF.machineModels)
                rend.material.color = offColor;

            foreach (Transform trans in tempF.transform) {
                if (trans.tag == "DATA") {
                    tempDV = trans.GetComponent<DataVec>();
                    foreach (Trit trit in tempDV.tritArr) {
                        trit.colorList = new Color[4] { offColor, posColor, negColor, noColor };
                        if (!trit.gameObject.activeInHierarchy)
                            trit.reset = true;
                        else
                            trit.StartCoroutine(trit.SetState(trit.state, 0));
                    }
                }
                else if (trans.tag == "LINK") {
                    tempLink = trans.GetComponent<Link>();
                    tempLink.colorList = new Color[5] { noColor, linkOffColor, onColor, dimColor2, errorColor };
                    if (!tempLink.gameObject.activeInHierarchy)
                        tempLink.reset = true;
                    else
                        tempLink.StartCoroutine(tempLink.SetState(tempLink.state, 0));
                }
            }
        }

        Trit tempTrit;
        GameObject[] allTrits = GameObject.FindGameObjectsWithTag("TRIT");
        foreach (GameObject gO in allTrits) {
            tempTrit = gO.GetComponent<Trit>();
            tempTrit.colorList = new Color[4] { offColor, posColor, negColor, noColor };
            tempTrit.StartCoroutine(tempTrit.SetState(tempTrit.state, 0));
            if (!gO.activeInHierarchy)
                tempTrit.reset = true;
        }

        GameObject[] allWPs = GameObject.FindGameObjectsWithTag("WAYPOINT");
        foreach (GameObject gO in allWPs)
            gO.GetComponent<Waypoint>().point.GetComponent<Renderer>().material.color = offColor;

        // nucleus and membrane recolor;
        foreach (OBJ tempObj in main.OBJarr) {
            foreach (Polygon memB in tempObj.pubMem.memRing)
                memB.rend.material.color = memColor;

            foreach (Polygon memB in tempObj.privMem.memRing)
                memB.rend.material.color = memColor;

            foreach (Polygon nucB in tempObj.nucleus.sectionList)
                nucB.rend.material.color = memColor;

            foreach (HoldFunct hold in tempObj.nucleus.NucList)
                hold.leg.rend.material.color = memColor;

            tempObj.nucleus.filler.rend.material.color = memColor;
        }

    }

    public static void SetTheme(string passTheme, Camera passCam) {
        Theme = passTheme;
        cam = passCam;

        Bloom bloom = (Bloom)cam.transform.GetComponent<Bloom>();
        float reds = 255f;
        float greens = 255f;
        float blues = 255f;
        float dimmer = .1f;
        float dimmer2 = .5f;
        float dimmer3 = .3f;

        switch (Theme) {
            case "BLUEPRINT":
                // Blueprints;
                reds = 210f;
                greens = 210f;
                blues = 255f;

                background = new Color(170f / 255f, 180f / 255f, 255f / 255f, 1f);
                // background = new Color(reds * .6f / 255f, greens * .6f / 255f, blues * .7f / 255f, 1f);
                backColor = new Color(170f / 255f, 230f / 255f, 255f / 255f, .8f);

                float offs = 0f;
                noColor = new Color(0f, 0f, 0f, 0f);
                offColor = new Color(reds * .7f / 255f, greens * .7f / 255f, blues / 255f, .8f);
                offColor2 = new Color((reds * .8f) / 255f, (greens * .8f) / 255f, blues / 255f, .9f);
                dimColor = new Color(reds * dimmer2 / 255f, greens * dimmer2 / 255f, blues * dimmer2 / 255f, .7f);
                dimColor2 = new Color(170f / 255f, 180f / 255f, 255f / 255f, .95f);
                onColor = new Color(240f / 255f, 240f / 255f, 255f / 255f, 1f);

                negColor = new Color(255f / 255f, 150f / 255f, 150f / 255f, 1f);
                posColor = new Color(220f / 255f, 220f / 255f, 255f / 255f, 1f);

                linkOffColor = new Color(130f / 255f, 130f / 255f, 250f / 255f, 1f);
                memColor = new Color(120f / 255f, 120f / 255f, 160f / 255f, 1f);

                mainFont = (Font)Resources.Load("Fonts/FFF_TUSJ");
                mainFontColor = Color.white;

                mainSizeMult = 1f;
                textOff = new Color(offs / 255f, offs / 255f, offs / 255f, 1f);

                secFont = (Font)Resources.Load("Fonts/Y14.5M-2009");
                secFontColor = Color.black;

                secSizeMult = 1.3f;

                cam.hdr = false;
                bloom.enabled = false;
                QualitySettings.antiAliasing = 8;
                break;
            case "ZION":
                // "this is Zion! And we are not afraid!"
                reds = 255f;
                greens = 255f;
                blues = 255f;

                background = new Color(245f / 255f, 245f / 255f, 245f / 255f, 1f);
                backColor = new Color(255f / 255f, 255f / 255f, 255f / 255f, 1f);

                noColor = new Color(1f, 1f, 1f, 0f);
                offColor = new Color(reds * dimmer / 255f, greens * dimmer / 255f, blues * dimmer / 255f, dimmer2);
                offColor2 = new Color(reds / 255f, greens / 255f, blues / 255f, .7f);
                dimColor = new Color(reds / 255f, greens / 255f, blues / 255f, .7f);
                dimColor2 = new Color(reds / 255f, greens / 255f, blues / 255f, .9f);
                onColor = Color.black;

                negColor = new Color(255f / 255f, 150f / 255f, 150f / 255f, 1f);
                posColor = new Color(1f, 1f, 1f, 1f);

                linkOffColor = new Color(215f / 255f, 215f / 255f, 215f / 255f, 1f);
                memColor = new Color(180f / 255f, 180f / 255f, 180f / 255f, 1f);

                mainFont = (Font)Resources.Load("Fonts/JLSDATAGOTHICR_NC");
                mainFontColor = Color.white;
                mainSizeMult = 1f;

                textOff = new Color(reds * dimmer / 255f, greens * dimmer / 255f, blues * dimmer / 255f, 1f);

                secFont = (Font)Resources.Load("Fonts/JLSDATAGOTHICR_NC");
                secFontColor = Color.black;
                secSizeMult = 1f;

                cam.hdr = false;
                bloom.enabled = false;
                QualitySettings.antiAliasing = 8;
                break;
            case "TRON":
                // "I tried to picture clusters of information as they moved through the computer..."
                reds = 170f;
                greens = 200f;
                blues = 255f;

                background = new Color(0f / 255f, 25f / 255f, 83f / 255f, 1f);
                // background = new Color((reds * dimmer) / 255f, (greens * dimmer) / 255f, (blues * dimmer) / 255f, 1f);
                backColor = new Color(reds / 255f, greens / 255f, blues / 255f, .8f);

                noColor = new Color(0f, 0f, 0f, 0f);
                offColor = new Color((reds * dimmer2) / 255f, (greens * dimmer2) / 255f, (blues * dimmer2) / 255f, dimmer2);
                offColor2 = new Color((reds * .7f) / 255f, (greens * .7f) / 255f, (blues) / 255f, .5f);
                dimColor = new Color(reds / 255f, greens / 255f, blues / 255f, .7f);
                dimColor2 = new Color(reds * .6f / 255f, greens * .6f / 255f, blues / 255f, .4f);
                onColor = new Color(reds / 255f, greens / 255f, blues / 255f, 1f);

                negColor = new Color(255f / 255f, 150f / 255f, 150f / 255f, 1f);
                posColor = new Color(200f / 255f, 200f / 255f, 255f / 255f, 1f);

                linkOffColor = new Color(20f / 255f, 70f / 255f, 130f / 255f, 1f);
                memColor = new Color((reds * dimmer3) / 255f, (greens * dimmer3) / 255f, (blues * dimmer3) / 255f, 1f);


                mainFont = (Font)Resources.Load("Fonts/FLYNN");
                mainFontColor = new Color(60f / 255f, 150f / 255f, 170f / 255f, 1f);

                mainSizeMult = 1f;
                textOff = new Color(200f / 255f, 200f / 255f, 230f / 255f, 1f);

                secFont = (Font)Resources.Load("Fonts/FRAMD");
                secFontColor = new Color(60f / 255f, 150f / 255f, 170f / 255f, 1f);

                secSizeMult = 1f;

                cam.hdr = true;
                bloom.enabled = true;
                QualitySettings.antiAliasing = 0;
                break;

            case "SKETCH":
                // scratch...;          
                background = new Color(250f / 255f, 240f / 255f, 200f / 255f, 1f);
                backColor = new Color(230f / 255f, 220f / 255f, 170f / 255f, 1f);

                offs = 0f;
                noColor = new Color(0f, 0f, 0f, 0f);
                offColor = new Color(140f / 255f, 140f / 255f, 140f / 255f, dimmer2);
                offColor2 = new Color(170f / 255f, 170f / 255f, 170f / 255f, dimmer2);
                dimColor = new Color(170f / 255f, 170f / 255f, 170f / 255f, .7f);
                dimColor2 = new Color(170f / 255f, 170f / 255f, 170f / 255f, .4f);
                onColor = Color.black;

                negColor = new Color(255f / 255f, 150f / 255f, 150f / 255f, 1f);
                posColor = new Color(1f, 1f, 1f, 1f);

                linkOffColor = new Color(170f / 255f, 170f / 255f, 170f / 255f, 1f);
                memColor = new Color(250f / 255f, 240f / 255f, 200f / 255f, 1f);

                mainFont = (Font)Resources.Load("Fonts/DANIEL");
                mainFontColor = Color.black;
                mainSizeMult = 1f;
                textOff = new Color(offs / 255f, offs / 255f, offs / 255f, 1f);

                secFont = (Font)Resources.Load("Fonts/ADOBE GARAMOND PRO REGULAR");
                secFontColor = Color.black;
                secSizeMult = 1f;

                backMat = main.paperMat;
                mainMat = main.shade1TMat;

                cam.hdr = false;
                bloom.enabled = false;
                QualitySettings.antiAliasing = 8;
                break;
            case "L33T":
                // h4ck3r;
                reds = 0f;
                greens = 255f;
                blues = 0f;

                background = new Color(0f / 255f, 0f / 255f, 0f / 255f, 1f);
                backColor = Color.yellow;

                noColor = new Color(0f, 0f, 0f, 0f);
                offColor = new Color(reds / 255f, greens / 255f, blues / 255f, .8f);
                offColor2 = new Color(reds / 255f, greens / 255f, blues / 255f, .6f);
                dimColor = new Color(reds / 255f, greens / 255f, blues / 255f, .7f);
                dimColor2 = new Color(reds / 255f, greens / 255f, blues / 255f, .4f);
                onColor = Color.yellow;

                negColor = Color.red;
                posColor = Color.yellow;

                linkOffColor = new Color(0f / 255f, 240f / 255f, 0f / 255f, 1f);
                memColor = new Color(0f / 255f, 90f / 255f, 0f / 255f, 1f);

                mainFont = (Font)Resources.Load("Fonts/JLSSPACEGOTHICR_NC");
                mainFontColor = Color.green;

                mainSizeMult = 1f;
                textOff = new Color(reds * dimmer / 255f, greens * dimmer / 255f, blues * dimmer / 255f, 1f);

                secFont = (Font)Resources.Load("Fonts/CODERS_CRUX");
                secFontColor = new Color(0f, 130f, 0f, 1f);
                secSizeMult = 2f;

                cam.hdr = false;
                bloom.enabled = false;
                QualitySettings.antiAliasing = 8;
                break;
            default:
                break;
        }

        backColor = new Color(backColor.r * backColor.a, backColor.g * backColor.a, backColor.b * backColor.a);

        noColor = new Color(noColor.r * noColor.a, noColor.g * noColor.a, noColor.b * noColor.a);
        offColor = new Color(offColor.r * offColor.a, offColor.g * offColor.a, offColor.b * offColor.a);
        offColor2 = new Color(offColor2.r * offColor2.a, offColor2.g * offColor2.a, offColor2.b * offColor2.a);
        dimColor = new Color(dimColor.r * dimColor.a, dimColor.g * dimColor.a, dimColor.b * dimColor.a);
        dimColor2 = new Color(dimColor2.r * dimColor2.a, dimColor2.g * dimColor2.a, dimColor2.b * dimColor2.a);
        onColor = new Color(onColor.r * onColor.a, onColor.g * onColor.a, onColor.b * onColor.a);

        negColor = new Color(negColor.r * negColor.a, negColor.g * negColor.a, negColor.b * negColor.a);
        posColor = new Color(posColor.r * posColor.a, posColor.g * posColor.a, posColor.b * posColor.a);

        linkOffColor = new Color(linkOffColor.r * linkOffColor.a, linkOffColor.g * linkOffColor.a, linkOffColor.b * linkOffColor.a);
        memColor = new Color(memColor.r * memColor.a, memColor.g * memColor.a, memColor.b * memColor.a);

        mainFontMat = main.mainFontMat;
        cam.backgroundColor = background;
    }

    public static void SetPause() {
        if (!paused) {
            Time.timeScale = 0f;
            paused = true;
        }
        else {
            Time.timeScale = 2f;
            paused = false;
        }
    }
}
