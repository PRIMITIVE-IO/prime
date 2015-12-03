using UnityEngine;
using System.Collections.Generic;
using UnityStandardAssets.ImageEffects;
using System.Collections;

public static class Settings
{

    // Mode and Speed Vars;
    public static bool ExplodeSolve = false;
    public static bool ExplodeTrits = true;
    public static int countDown = 40;
    public static int longDMult = 3;
    public static int midDMult = 3;
    public static bool paused = false;
    public static int camCD = 40;
    public static int cycleCD = 80;

    // Theme;
    public static string Theme;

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

    // Theme Text Vars;
    public static TypogenicFont mainFont;
    public static Material mainFontMat;
    public static Material mainFontMatO;
    public static float mainSizeMult;
    public static Color textOff;

    public static TypogenicFont secFont;
    public static Material secFontMat;
    public static Material secFontMatO;
    public static float secSizeMult;

    // Theme Materials
    public static Material mainMat;
    public static Material backMat;

    public static float varD1 = 15f;
    public static float tritD = 3f;

    public static void SetTheme(string passTheme, Main main, Camera cam)
    {
        Theme = passTheme;
        Bloom bloom = (Bloom)cam.transform.GetComponent<Bloom>();
        float reds = 255f;
        float greens = 255f;
        float blues = 255f;
        float dimmer = .1f;
        float dimmer2 = .5f;
        float dimmer3 = .3f;
        switch (Theme)
        {
            case "TRON":
                // "I tried to picture clusters of information as they moved through the computer..."
                reds = 170f;
                greens = 200f;
                blues = 255f;

                background = new Color((reds * dimmer) / 255f, (greens * dimmer) / 255f, (blues * dimmer) / 255f, 1f);
                backColor = new Color(reds / 255f, greens / 255f, blues / 255f, .8f);

                noColor = new Color(0f, 0f, 0f, 0f);
                offColor = new Color((reds * dimmer2) / 255f, (greens * dimmer2) / 255f, (blues * dimmer2) / 255f, .5f);
                offColor2 = new Color((reds * dimmer2) / 255f, (greens * dimmer2) / 255f, (blues * dimmer2) / 255f, .3f);
                dimColor = new Color(reds / 255f, greens / 255f, blues / 255f, .7f);
                dimColor2 = new Color(reds / 255f, greens / 255f, blues / 255f, .4f);
                onColor = new Color(reds / 255f, greens / 255f, blues / 255f, 1f);

                negColor = new Color(255f / 255f, 150f / 255f, 150f / 255f, 1f);
                posColor = new Color(200f / 255f, 200f / 255f, 255f / 255f, 1f);

                linkOffColor = new Color((reds * dimmer3) / 255f, (greens * dimmer3) / 255f, (blues * dimmer3) / 255f, 1f);

                mainFont = main.franklinGMC;
                mainFontMat = main.franklinGMC_Mat;
                mainFontMatO = main.franklinGMC_Mat;
                mainSizeMult = 1f;
                textOff = new Color(.1f / 255f, .1f / 255f, .1f / 255f, 1f);

                secFont = main.flynn;
                secFontMat = main.flynn_Mat;
                secFontMatO = main.flynnO_Mat;
                secSizeMult = 1f;

                backMat = new Material(main.toonShaderO);
                mainMat = new Material(main.toonShaderO);

                cam.hdr = true;
                bloom.enabled = true;
                QualitySettings.antiAliasing = 0;
                break;
            case "ZION":
                // "this is Zion! And we are not afraid!"
                reds = 255f;
                greens = 255f;
                blues = 255f;

                background = new Color(255f / 255f, 255f / 255f, 255f / 255f, 1f);
                backColor = new Color(255f / 255f, 255f / 255f, 255f / 255f, 1f);

                noColor = new Color(1f, 1f, 1f, 0f);
                offColor = new Color(reds * dimmer / 255f, greens * dimmer / 255f, blues * dimmer / 255f, .5f);
                offColor2 = new Color(reds * dimmer / 255f, greens * dimmer / 255f, blues * dimmer / 255f, .3f);
                dimColor = new Color(reds / 255f, greens / 255f, blues / 255f, .7f);
                dimColor2 = new Color(reds / 255f, greens / 255f, blues / 255f, .4f);
                onColor = Color.black;

                negColor = new Color(255f / 255f, 150f / 255f, 150f / 255f, 1f);
                posColor = new Color(1f, 1f, 1f, 1f);

                linkOffColor = new Color(240f / 255f, 240f / 255f, 240f / 255f, 1f);

                mainFont = main.dataGoth;
                mainFontMat = main.dataGoth_Mat;
                mainFontMatO = main.daniel_MatO;
                mainSizeMult = 1f;
                textOff = new Color(reds * dimmer / 255f, greens * dimmer / 255f, blues * dimmer / 255f, 1f);

                secFont = main.dataGoth;
                secFontMat = main.dataGoth_Mat;
                secFontMatO = main.dataGothO_Mat;
                secSizeMult = 1f;

                backMat = new Material(main.toonShaderO);
                mainMat = new Material(main.toonShaderO);

                cam.hdr = false;
                bloom.enabled = false;
                QualitySettings.antiAliasing = 4;
                break;
            case "BLUE":
                // Blueprints;
                reds = 200f;
                greens = 200f;
                blues = 255f;

                background = new Color(reds * .6f / 255f, greens * .6f / 255f, blues * .7f / 255f, 1f);
                backColor = new Color(150f / 255f, 210f / 255f, 250f / 255f, .8f);

                float offs = 0f;
                noColor = new Color(0f, 0f, 0f, 0f);
                offColor = new Color(reds * dimmer3 / 255f, greens * dimmer3 / 255f, blues * dimmer3 / 255f, .5f);
                offColor2 = new Color(reds * dimmer / 255f, greens * dimmer / 255f, blues * dimmer / 255f, .3f);
                dimColor = new Color(reds * dimmer2 / 255f, greens * dimmer2 / 255f, blues * dimmer2 / 255f, .7f);
                dimColor2 = new Color(reds * dimmer2 / 255f, greens * dimmer2 / 255f, blues * dimmer2 / 255f, .4f);
                onColor = new Color(reds / 255f, greens / 255f, blues / 255f, 1f);

                negColor = new Color(255f / 255f, 150f / 255f, 150f / 255f, 1f);
                posColor = new Color(200f / 255f, 200f / 255f, 255f / 255f, 1f);

                linkOffColor = new Color(60f / 255f, 60f / 255f, 130f / 255f, 1f);

                mainFont = main.franklinGMC;
                mainFontMat = main.franklinGMC_Mat;
                mainFontMatO = main.franklinGMC_Mat;
                mainSizeMult = 1f;
                textOff = new Color(offs / 255f, offs / 255f, offs / 255f, 1f);

                secFont = main.flynn;
                secFontMat = main.flynn_Mat;
                secFontMatO = main.flynnO_Mat;
                secSizeMult = 1f;

                backMat = new Material(main.toonShaderO);
                mainMat = new Material(main.toonShaderO);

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
                offColor = new Color(140f / 255f, 140f / 255f, 140f / 255f, .5f);
                offColor2 = new Color(170f / 255f, 170f / 255f, 170f / 255f, .5f);
                dimColor = new Color(170f / 255f, 170f / 255f, 170f / 255f, .7f);
                dimColor2 = new Color(170f / 255f, 170f / 255f, 170f / 255f, .4f);
                onColor = Color.black;

                negColor = new Color(255f / 255f, 150f / 255f, 150f / 255f, 1f);
                posColor = new Color(1f, 1f, 1f, 1f);

                linkOffColor = new Color(250f / 255f, 240f / 255f, 200f / 255f, 1f);

                mainFont = main.daniel;
                mainFontMat = main.daniel_Mat;
                mainFontMatO = main.daniel_MatO;
                mainSizeMult = 1f;
                textOff = new Color(offs / 255f, offs / 255f, offs / 255f, 1f);

                secFont = main.daniel;
                secFontMat = main.daniel_Mat;
                secFontMatO = main.daniel_MatO;
                secSizeMult = 1f;

                backMat = main.paperMat;
                mainMat = main.shade1TMat;

                cam.hdr = false;
                bloom.enabled = false;
                QualitySettings.antiAliasing = 4;
                break;
            case "ROBOCOP":
                // Blueprints;
                background = new Color(0f / 255f, 0f / 255f, 0f / 255f, 1f);
                backColor = new Color(0f / 255f, 0f / 255f, 0f / 255f, .8f);

                offs = 240f;
                noColor = new Color(0f, 0f, 0f, 0f);
                offColor = new Color(255f / 255f, 255f / 255f, 255f / 255f, .5f);
                offColor2 = new Color(255f / 255f, 255f / 255f, 255f / 255f, .3f);
                dimColor = new Color(255f / 255f, 255f / 255f, 255f / 255f, .7f);
                dimColor2 = new Color(255f / 255f, 255f / 255f, 255f / 255f, .4f);
                onColor = new Color(255f / 255f, 255f / 255f, 255f / 255f, 1f);

                negColor = new Color(255f / 255f, 150f / 255f, 150f / 255f, 1f);
                posColor = new Color(200f / 255f, 200f / 255f, 255f / 255f, 1f);

                float linkOff = 120f;
                linkOffColor = new Color(linkOff / 255f, linkOff / 255f, linkOff / 255f, 1f);

                mainFont = main.dataGoth;
                mainFontMat = main.dataGoth_Mat;
                mainFontMatO = main.dataGothO_Mat;
                mainSizeMult = 1f;
                textOff = new Color(offs / 255f, offs / 255f, offs / 255f, 1f);

                secFont = main.flynn;
                secFontMat = main.flynn_Mat;
                secFontMatO = main.flynnO_Mat;
                secSizeMult = 1f;

                backMat = new Material(main.toonShaderO);
                mainMat = new Material(main.toonShaderO);

                cam.hdr = true;
                bloom.enabled = true;
                QualitySettings.antiAliasing = 0;
                break;
            default:
                break;
        }

        cam.backgroundColor = background;
    }

    public static void SetPause()
    {
        if (!paused)
        {
            Time.timeScale = 0f;
            paused = true;
        }
        else
        {
            Time.timeScale = 2f;
            paused = false;
        }
    }
}
