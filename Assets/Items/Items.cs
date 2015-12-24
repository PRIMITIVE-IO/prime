using UnityEngine;
using UnityEngine.UI;

/* Static class for procedurally generating GameObjects and Scripts;
*/

public static class Items {

    public static StraightLink NewStraightLink(Waypoint from, Waypoint to, Transform parent) {
        GameObject linkGO = new GameObject();
        linkGO.tag = "LINK";
        linkGO.name = linkGO.tag;
        linkGO.transform.parent = parent;

        // add link;
        StraightLink newLink = linkGO.AddComponent<StraightLink>();
        newLink.From = from;
        newLink.To = to;
        from.refLinks.Add(newLink);
        to.refLinks.Add(newLink);

        // newLink.Init();
        GameObject firstLinkGO = new GameObject();
        firstLinkGO.name = "BaseLink";
        firstLinkGO.transform.parent = linkGO.transform;

        Polygon firstLink = firstLinkGO.AddComponent<Polygon>();
        newLink.Clones.Push(firstLink);

        AddMesh(firstLinkGO, firstLink, false);

        firstLink.rend = firstLink.GetComponent<Renderer>();
        firstLink.rend.material.color = Settings.linkOffColor;

        return newLink;
    }

    public static CircleLink NewCircleLink(Waypoint from, Waypoint to, OBJ center, Transform parent) {
        GameObject linkGO = new GameObject();
        linkGO.tag = "LINK";
        linkGO.name = linkGO.tag;

        // add link;
        CircleLink newLink = linkGO.AddComponent<CircleLink>();
        newLink.center = center;
        newLink.From = from;
        newLink.To = to;
        from.refLinks.Add(newLink);
        to.refLinks.Add(newLink);
        newLink.transform.parent = parent;

        // newLink.Init();
        GameObject firstLinkGO = new GameObject();
        firstLinkGO.name = "BaseLink";
        firstLinkGO.transform.parent = linkGO.transform;

        Polygon firstLink = firstLinkGO.AddComponent<Polygon>();
        newLink.Clones.Push(firstLink);

        AddMesh(firstLinkGO, firstLink, false);

        firstLink.rend = firstLink.GetComponent<Renderer>();
        firstLink.rend.material.color = Settings.linkOffColor;

        return newLink;
    }

    public static Ring NewRing() {
        GameObject ringGO = new GameObject();
        ringGO.tag = "RING";
        ringGO.name = ringGO.tag;

        // add link;
        Ring newRing = (Ring)ringGO.AddComponent<Ring>();
        AddMesh(ringGO, (Polygon)newRing, false);

        newRing.rend = newRing.GetComponent<Renderer>();
        newRing.GetComponent<Renderer>().material.color = Settings.linkOffColor;

        return newRing;
    }

    public static Waypoint NewWaypoint(bool inpRet, string passName) {
        GameObject wpGO = new GameObject();
        wpGO.tag = "WAYPOINT";
        wpGO.name = passName;
        Waypoint newWP = wpGO.AddComponent<Waypoint>();
        if (inpRet) {
            newWP.DrawHandles();
            newWP.DrawName(passName);
        }
        return newWP;
    }

    public static DataVec NewData(int passNum) {
        // create VAR;
        GameObject dataGO = new GameObject();
        dataGO.tag = "DATA";
        dataGO.name = dataGO.tag + passNum.ToString();
        DataVec dataContScript = (DataVec)dataGO.AddComponent<DataVec>();
        dataContScript.SetDec(passNum);
        dataContScript.Toggle(false, 0);
        return dataContScript;
    }

    public static ArrayVec NewArray(int length) {
        GameObject arrayGO = new GameObject();
        arrayGO.tag = "ARRAY";
        arrayGO.name = "Array";
        ArrayVec arrayVec = arrayGO.AddComponent<ArrayVec>();
        arrayVec.AddInps(length);
        arrayVec.Toggle(false, 0);
        return arrayVec;
    }

    public static FunctCont NewFunctCont(string name, bool baseFC) {
        // create Function Container;
        GameObject functContGO = new GameObject();
        functContGO.tag = "FUNCTCONT";
        functContGO.name = name;
        FunctCont functCont = functContGO.AddComponent<FunctCont>();

        functCont.baseFC = baseFC;
        functCont.AddIO();
        return functCont;
    }

    public static Function NewFunct(string functName, bool baseF, int numInp) {
        GameObject newGO = new GameObject();
        newGO.tag = "FUNCT";
        newGO.name = functName;
        switch (functName) {
            case "IO":
                newGO.AddComponent<IOFunct>();
                break;
            case "ADD":
                newGO.AddComponent<AddFunct>();
                break;
            case "MULT":
                newGO.AddComponent<MultFunct>();
                break;
            case "MOD":
                newGO.AddComponent<ModFunct>();
                break;
            case "COMP":
                newGO.AddComponent<CompFunct>();
                break;
            case "CALL":
                CallFunct newCall = newGO.AddComponent<CallFunct>();
                newCall.AddInpWPs(numInp);
                break;
            default:
                break;
        }
        Function newF = (Function)newGO.transform.GetComponent<Function>();
        newF.baseF = baseF;
        newF.InitContGOs();
        newF.DrawBase();
        newF.DrawMachinery();
        newF.StartCoroutine(newF.SetState(1, 0));
        return newF;
    }

    public static OBJ NewObj(string passName) {
        GameObject newObjGO = new GameObject();
        newObjGO.name = passName;
        newObjGO.tag = "OBJECT";
        OBJ newObj = (OBJ)newObjGO.AddComponent<OBJ>();
        return newObj;
    }

    public static Polygon NewPoly(bool collider) {
        GameObject newPolyGO = new GameObject();
        newPolyGO.tag = "POLYGON";
        newPolyGO.name = "Polygon";

        Polygon newPoly = (Polygon)newPolyGO.AddComponent<Polygon>();
        AddMesh(newPolyGO, newPoly, collider);
        newPoly.rend = newPolyGO.GetComponent<Renderer>();

        return newPoly;
    }

    static void AddMesh(GameObject polyGO, Polygon basePoly, bool collider) {
        // add mesh;
        MeshFilter filter = polyGO.AddComponent(typeof(MeshFilter)) as MeshFilter;
        Mesh msh = new Mesh();
        filter.mesh = msh;
        polyGO.AddComponent(typeof(MeshRenderer));
        polyGO.transform.GetComponent<Renderer>().material = Settings.mainMat;
        basePoly.meshFilter = filter;

        // ..... mesh colliders are creating invalid geometry when scaled to zero...;
        // ..... "cleaning the mesh failed"...;
        // add collider;
        if (collider) {
            MeshCollider col = (MeshCollider)polyGO.AddComponent(typeof(MeshCollider));
            col.sharedMesh = msh;
            basePoly.meshCollider = col;
        }
    }

    public static TypogenicText NewText(string passText, int passState, int fontT, float fontSize, TTextAlignment align, bool outline) {
        GameObject textBox = new GameObject();
        textBox.tag = "TEXT";
        textBox.name = "TextBox";
        GameObject text = new GameObject();
        text.name = "TypoText:" + passText;
        TypogenicText tt = text.AddComponent<TypogenicText>();
        tt.Alignment = align;
        tt.Text = passText;
        if (fontT == 0) {
            tt.Font = Settings.mainFont;
            if (outline)
                text.GetComponent<Renderer>().material = Settings.mainFontMatO;
            else
                text.GetComponent<Renderer>().material = Settings.mainFontMat;
            tt.Size = fontSize * Settings.mainSizeMult;
        }
        else {
            tt.Font = Settings.secFont;
            if (outline)
                text.GetComponent<Renderer>().material = Settings.secFontMatO;
            else
                text.GetComponent<Renderer>().material = Settings.secFontMat;

            tt.Size = fontSize * Settings.secSizeMult;
        }

        tt.SetState(passState);

        tt.transform.Rotate(Vector3.right, 90f);
        tt.transform.Translate(Vector3.up * fontSize * .05f);
        text.transform.parent = textBox.transform;
        return tt;
    }

    public static BoundingBox NewBoundingBox() {
        GameObject boundingGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
        boundingGO.name = "BoundingBox";
        BoundingBox bounding = boundingGO.AddComponent<BoundingBox>();
        return bounding;

    }

    public static void AddCanvas(GameObject passGO) {
        Canvas can = passGO.AddComponent<Canvas>();
        can.renderMode = RenderMode.ScreenSpaceOverlay;

        passGO.AddComponent<CanvasScaler>();
        passGO.AddComponent<GraphicRaycaster>();

    }

    public static Text NewText2(string passText, int fontSize, TextAnchor align) {
        GameObject textBox = new GameObject();

        Text text = textBox.AddComponent<Text>();
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.resizeTextMaxSize = 100;
        text.resizeTextMinSize = 1;
        //text.material = mainFontMat;        
        text.name = passText;
        // text.font = mainFont;
        text.alignment = align;
        text.text = passText;
        text.fontSize = fontSize;
        text.color = Settings.textOff;

        return text;
    }



}
