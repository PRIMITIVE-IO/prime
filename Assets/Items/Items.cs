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

    public static CircleLink NewCircleLink(Waypoint from, Waypoint to, MonoBehaviour center, Transform parent) {
        GameObject linkGO = new GameObject();
        linkGO.tag = "LINK";
        linkGO.name = linkGO.tag;

        // add link;
        CircleLink newLink = linkGO.AddComponent<CircleLink>();
        if (center.GetComponent<OBJ>())
            newLink.center = center.GetComponent<OBJ>();
        else if (center.GetComponent<IOFunct>())
            newLink.placeHolder = center.GetComponent<IOFunct>();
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

    public static LinkGroup NewLinkGroup(string name) {
        GameObject go = new GameObject();
        go.name = name;
        return go.AddComponent<LinkGroup>();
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

    public static DataVec NewData(GameObject dataGO, int passNum) {
        // create VAR;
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

    public static FunctCont NewFunctCont(GameObject functContGO, string name, bool baseFC) {
        // create Function Container;
        functContGO.tag = "FUNCTCONT";
        functContGO.name = name;
        FunctCont functCont = functContGO.AddComponent<FunctCont>();

        functCont.baseFC = baseFC;
        functCont.AddIO();
        return functCont;
    }

    public static Function NewFunct(GameObject newGO, string functName, bool baseF, int numInp) {
        newGO.tag = "FUNCT";

        if (functName == "+")
            functName = "ADD";
        else if (functName == "-")
            functName = "SUB";
        else if (functName == "*")
            functName = "MULT";
        else if (functName == "%")
            functName = "MOD";
        else if (functName == "comp")
            functName = "COMP";

        newGO.name = functName;
        if (functName == "IO")
            newGO.AddComponent<IOFunct>();
        else if (functName == "ADD")
            newGO.AddComponent<AddFunct>();
        else if (functName == "SUB")
            newGO.AddComponent<SubFunct>();
        else if (functName == "MULT")
            newGO.AddComponent<MultFunct>();
        else if (functName == "MOD")
            newGO.AddComponent<ModFunct>();
        else if (functName == "COMP")
            newGO.AddComponent<CompFunct>();
        else if (functName == "CALL") {
            CallFunct newCall = newGO.AddComponent<CallFunct>();
            newCall.AddInpWPs(numInp);
        }
        else
            throw new System.NotImplementedException();

        Function newF = (Function)newGO.transform.GetComponent<Function>();
        newF.baseF = baseF;
        newF.InitContGOs();
        newF.DrawBase();
        newF.DrawMachinery();
        newF.StartCoroutine(newF.SetState(1, 0));
        return newF;
    }

    public static OBJ NewObj(GameObject newObjGO, string passName) {
        newObjGO.name = passName;
        newObjGO.tag = "OBJECT";
        OBJ newObj = (OBJ)newObjGO.AddComponent<OBJ>();
        newObj.label.text = passName;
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
        polyGO.transform.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        polyGO.transform.GetComponent<Renderer>().receiveShadows = false;
        polyGO.transform.GetComponent<Renderer>().useLightProbes = false;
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

    public static BoundingBox NewBoundingBox() {
        GameObject boundingGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
        boundingGO.name = "BoundingBox";
        BoundingBox bounding = boundingGO.AddComponent<BoundingBox>();
        return bounding;

    }

    public static void AddCanvas(GameObject passGO, RenderMode passMode) {
        Canvas can = passGO.AddComponent<Canvas>();
        can.renderMode = passMode;

        passGO.AddComponent<CanvasScaler>();
        passGO.AddComponent<GraphicRaycaster>();

    }

    public static Text NewText(string passText, bool mainF, int fontSize, TextAnchor align) {
        GameObject textBox = new GameObject();
        textBox.transform.Rotate(Vector3.right * 90f);
        textBox.name = passText;


        Text text = textBox.AddComponent<Text>();
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.resizeTextMaxSize = 1000;
        text.resizeTextMinSize = 1;
        text.name = passText;
        float fontMult;
        if (mainF) {
            textBox.tag = "MAINTEXT";
            text.font = Settings.mainFont;
            text.material = Settings.mainFontMat;
            text.color = Settings.mainFontColor;
            fontMult = Settings.mainSizeMult;
            if (Settings.Theme == "ZION") {
                Outline oL = textBox.AddComponent<Outline>();
                oL.effectColor = Color.black;
                oL.effectDistance = new Vector2(8f * Settings.globalScale, 8f * Settings.globalScale);
            }
        }
        else {
            textBox.tag = "SECTEXT";
            text.font = Settings.secFont;
            text.material = Settings.mainFontMat;
            text.color = Settings.secFontColor;
            fontMult = Settings.secSizeMult;
        }
        text.alignment = align;
        text.text = passText;
        text.fontSize = System.Convert.ToInt32((float)fontSize * fontMult * 10f);
        float sclr = 1f * Settings.globalScale;
        if (text.fontSize > 400)
            sclr = ((float)text.fontSize / 400f) * Settings.globalScale;


        textBox.transform.localScale = new Vector3(.01f * sclr, .01f * sclr, .01f * sclr);
        return text;
    }

}
