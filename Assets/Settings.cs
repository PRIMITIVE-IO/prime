using UnityEngine;
using UnityStandardAssets.ImageEffects;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.VR;

public static class Settings {

    // Mode Vars;
    public static bool ExplodeSolve = false;
    public static bool ExplodeTrits = false;
    //  public static bool vrMode = VRDevice.isPresent;
    //  public static bool vrMode = (VRSettings.loadedDevice != VRDeviceType.None);
    public static bool vrMode = SteamVR.active;
    public static bool VIVE = SteamVR.active;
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
    public static float chestHeight = 1.2f;

    // Theme;
    public static string Theme;
    public static Main main;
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

    public static void InitMaterials(Main passMain) {
        main = passMain;

        backMat = new Material(main.mainShader);
        mainMat = new Material(main.mainShader);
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

        // code box / execution timeline;
        if (Theme == "ZION" || Theme == "SKETCH") {
            main.CE.codeBack.rend.material.color = new Color(0f, 0f, 0f, .15f);
            main.CE.codeLink.GetComponent<Renderer>().material.color = new Color(0f, 0f, 0f, .05f);

            foreach (Breadcrumbs bC in main.program.ExecutionStack)
                bC.SetColor(new Color(0f, 0f, 0f, .4f));

        }
        else {
            main.CE.codeBack.rend.material.color = new Color(1f, 1f, 1f, .15f);
            main.CE.codeLink.GetComponent<Renderer>().material.color = new Color(1f, 1f, 1f, .15f);

            foreach (Breadcrumbs bC in main.program.ExecutionStack)
                bC.SetColor(new Color(1f, 1f, 1f, .4f));

        }

        // fonts;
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

        // scale text in Code Editor;
        if (Theme == "L33T")
            main.CE.codeText.fontSize = System.Convert.ToInt16(14f * secSizeMult * 10f);
        else
            main.CE.codeText.fontSize = System.Convert.ToInt16(20f * secSizeMult * 10f);
        main.CE.gameObject.SetActive(oldActive);

        // links;
        Link tempLink;
        GameObject[] allLinks = GameObject.FindGameObjectsWithTag("LINK");
        foreach (GameObject gO in allLinks) {
            tempLink = gO.GetComponent<Link>();
            tempLink.colorList = new Color[5] { noColor, linkOffColor, onColor, dimColor, errorColor };
            tempLink.StartCoroutine(tempLink.SetState(tempLink.Clones[0], tempLink.state, 0));
            if (!tempLink.gameObject.activeInHierarchy)
                tempLink.reset = true;
        }


        // trits;
        Trit tempTrit;
        GameObject[] allTrits = GameObject.FindGameObjectsWithTag("TRIT");
        foreach (GameObject gO in allTrits) {
            tempTrit = gO.GetComponent<Trit>();
            tempTrit.colorList = new Color[4] { offColor, posColor, negColor, noColor };
            tempTrit.SetState(tempTrit.state, 0);
            if (!gO.activeInHierarchy)
                tempTrit.reset = true;
        }

        // waypoints;
        GameObject[] allWPs = GameObject.FindGameObjectsWithTag("WAYPOINT");
        foreach (GameObject gO in allWPs)
            gO.GetComponent<Waypoint>().point.GetComponent<Renderer>().material.color = offColor;

        // full traversal;
        Function tempF;
        DataVec tempDV;
        List<FunctCont> allFCs = new List<FunctCont>();
        List<Link> allLink = new List<Link>();
        foreach (OBJGroup objGroup in main.program.objStack) {
            foreach (OBJ tempObj in objGroup.OBJarr) {
                allFCs.AddRange(tempObj.pubMem.functCList);
                allFCs.AddRange(tempObj.privMem.functCList);

                foreach (Polygon memB in tempObj.pubMem.memRing)
                    memB.rend.material.color = memColor;

                foreach (Polygon memB in tempObj.privMem.memRing)
                    memB.rend.material.color = memColor;

                foreach (Polygon nucB in tempObj.nucleus.sectionList)
                    nucB.rend.material.color = memColor;

                foreach (HoldFunct hold in tempObj.nucleus.NucList)
                    hold.leg.rend.material.color = memColor;

                foreach (Waypoint wp in tempObj.pubMem.memCondWPs)
                    allLink.Add(wp.myMemLink);

                allLink.Add(tempObj.privMem.intMemLinkL);
                allLink.Add(tempObj.privMem.intMemLinkR);

                foreach (StraightLink sL in tempObj.pubMem.intObjLinks)
                    allLink.Add(sL);

                tempObj.nucleus.outlineColorList = new Color[5] { noColor, outOffColor, onColor, dimColor, errorColor };
                tempObj.nucleus.filler.rend.material.color = memColor;
            }
            foreach (FunctCont fC in allFCs) {
                foreach (Transform trans in fC.transform) {
                    if (trans.tag == "LINK") {
                        tempLink = trans.GetComponent<Link>();
                        tempLink.colorList = new Color[5] { noColor, linkOffColor, onColor, dimColor, errorColor };
                        if (!tempLink.gameObject.activeInHierarchy)
                            tempLink.reset = true;
                        else
                            tempLink.StartCoroutine(tempLink.SetState(tempLink.Clones[0], tempLink.state, 0));
                    }
                }

                foreach (Monad mon in fC.monadList) {
                    if (mon.GetComponent<Function>()) {
                        tempF = mon.GetComponent<Function>();
                        tempF.outlineColorList = new Color[5] { noColor, outOffColor, onColor, dimColor, errorColor };
                        tempF.backColorList = new Color[5] { noColor, backOffColor, backOnColor, dimColor, errorColor };
                        tempF.machColorList = new Color[5] { noColor, offColor, backOnColor, dimColor, errorColor };
                        if (tempF.gameObject.activeInHierarchy)
                            tempF.StartCoroutine(tempF.SetState(tempF.state, 0));
                        else
                            tempF.reset = true;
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
                                        trit.SetState(trit.state, 0);
                                }
                            }

                        }

                    }

                    if (mon.GetComponent<IOFunct>()) {
                        foreach (Link l in mon.GetComponent<IOFunct>().entryLinksL)
                            allLink.Add(l);
                        foreach (Link l in mon.GetComponent<IOFunct>().entryLinksR)
                            allLink.Add(l);
                    }
                }

                foreach (Link link in allLink) {
                    link.colorList = new Color[5] { noColor, linkOffColor, onColor, dimColor, errorColor };

                    if (link.gameObject.activeInHierarchy)
                        link.SetState(link.Clones[0], link.state, 0);
                    else
                        link.reset = true;
                }
            }
        }
    }

    public static void SetTheme(string passTheme, Camera passCam) {
        Theme = passTheme;
        cam = passCam;

        Bloom bloom = (Bloom)cam.transform.GetComponent<Bloom>();
        float reds;
        float greens;
        float blues;

        noColor = new Color(0f, 0f, 0f, 0f);
        cam.hdr = false;
        if (!VIVE)
            bloom.enabled = false;
        QualitySettings.antiAliasing = 8;
        if (Theme == "TRON" && !vrMode && !VIVE) {
            cam.hdr = true;
            bloom.enabled = true;
            QualitySettings.antiAliasing = 0;
        }

        switch (Theme) {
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

                backMat = main.paperMat;
                mainMat = main.shade1TMat;

                break;
            case "L33T":
                // h4ck3r;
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

        mainFontMat = main.mainFontMat;
        cam.backgroundColor = background;
    }

    public static void SetPause() {
        if (!paused) {
            Time.timeScale = 0f;
            paused = true;
        }
        else {
            Time.timeScale = 1f;
            paused = false;
        }
    }
}
