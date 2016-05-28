using UnityEngine;
using UnityEngine.UI;

/* Static class for procedurally generating GameObjects and Scripts;
*/

public static class Items {

    public static StraightLink NewStraightLink(Waypoint from, Waypoint to, Transform parent) {
        GameObject linkGO = new GameObject();
        linkGO.tag = "LINK";
        linkGO.name = linkGO.tag;
        linkGO.transform.SetParent(parent, false);

        // add link;
        StraightLink newLink = linkGO.AddComponent<StraightLink>();
        newLink.straightLink = true;
        newLink.From = from;
        newLink.To = to;
        from.mySendLinks.Add(newLink);
        to.myReceiveLinks.Add(newLink);
        from.refLinks.Add(newLink);
        to.refLinks.Add(newLink);

        //    Polygon firstLink = firstLinkGO.AddComponent<Polygon>();
        GameObject firstLinkGO = GameObject.Instantiate(Shapes.quad.gameObject);
        firstLinkGO.SetActive(true);
        Polygon firstLink = firstLinkGO.GetComponent<Polygon>();
        firstLinkGO.transform.localScale = new Vector3(newLink.LW * .5f, newLink.LW * .5f, newLink.LW * .5f);
        firstLink.name = "BaseLink";
        newLink.Clones.Add(firstLink);
        firstLink.colorList = newLink.colorList;
        firstLink.SetState(1, 0);
        firstLink.transform.SetParent(linkGO.transform, false);

        return newLink;
    }

    public static CircleLink NewCircleLink(Waypoint from, Waypoint to, MonoBehaviour center, Transform parent) {
        GameObject linkGO = new GameObject();
        linkGO.tag = "LINK";
        linkGO.name = linkGO.tag;

        // add link;
        CircleLink newLink = linkGO.AddComponent<CircleLink>();
        if (center.GetComponent<ObjectGC>())
            newLink.center = center.GetComponent<ObjectGC>();
        else if (center.GetComponent<IOGC>())
            newLink.placeHolder = center.GetComponent<IOGC>();
        newLink.From = from;
        newLink.To = to;
        from.mySendLinks.Add(newLink);
        to.myReceiveLinks.Add(newLink);
        from.refLinks.Add(newLink);
        to.refLinks.Add(newLink);
        newLink.transform.SetParent(parent, false);

        // newLink.Init();
        GameObject firstLinkGO = new GameObject();
        firstLinkGO.name = "BaseLink";
        firstLinkGO.transform.SetParent(linkGO.transform, false);

        Polygon firstLink = firstLinkGO.AddComponent<Polygon>();
        newLink.Clones.Add(firstLink);

        AddMesh(firstLinkGO, firstLink, false);

        firstLink.rend = firstLink.GetComponent<Renderer>();
        firstLink.colorList = newLink.colorList;
        firstLink.SetState(1, 0);

        return newLink;
    }

    public static LinkGroup NewLinkGroup(string name) {
        GameObject go = new GameObject();
        go.name = name;
        go.tag = "LINKGROUP";
        return go.AddComponent<LinkGroup>();
    }

    public static Socket NewSocket() {
        GameObject ringGO = new GameObject();
        ringGO.tag = "SOCKET";
        ringGO.name = "SOCKET[INT]";

        // add link;
        Socket newSocket = (Socket)ringGO.AddComponent<Socket>();
        newSocket.type = "INT";
        AddMesh(ringGO, (Polygon)newSocket, false);

        newSocket.rend = newSocket.GetComponent<Renderer>();
        newSocket.GetComponent<Renderer>().material.color = Settings.linkOffColor;

        return newSocket;
    }

    public static Waypoint NewWaypoint(bool drawPoint, string passName, bool drawName) {
        GameObject wpGO = new GameObject();
        wpGO.tag = "WAYPOINT";
        wpGO.name = passName;
        Waypoint newWP = wpGO.AddComponent<Waypoint>();
        if (drawPoint)
            newWP.DrawPoint();

        if (drawName)
            newWP.DrawName();

        return newWP;
    }

    public static DataVec NewData(GameObject dataGO, int passNum) {
        // create VAR;
        dataGO.tag = "DATA";
        dataGO.name = "INT:" + passNum.ToString();
        DataVec newDV = dataGO.AddComponent<DataVec>();
        newDV.type = "INT";
        newDV.value = passNum;
        return newDV;
    }

    public static ArrayVec NewArray(int length) {
        GameObject arrayGO = new GameObject();
        arrayGO.tag = "ARRAY";
        arrayGO.name = "Array[INT]";
        ArrayVec arrayVec = arrayGO.AddComponent<ArrayVec>();
        arrayVec.AddInps(length);
        arrayVec.Toggle(false, 0);
        return arrayVec;
    }

    public static GameObject NewProg() {
        GameObject newProgGO = new GameObject();
        newProgGO.tag = "PROGRAM";

        ProgramSC psc = newProgGO.AddComponent<ProgramSC>();
        ProgramGC pgc = newProgGO.AddComponent<ProgramGC>();

        psc.pgc = pgc;
        pgc.psc = psc;

        // Set persistent vars;
        psc.primeEnv = GameObject.FindGameObjectWithTag("PRIMEENV").GetComponent<PrimeEnv>();
        psc.LC = newProgGO.AddComponent<LinkController>();

        return newProgGO;
    }

    public static GameObject NewObj() {
        GameObject newObjGO = new GameObject();
        newObjGO.tag = "OBJECT";

        ObjectSC osc = newObjGO.AddComponent<ObjectSC>();
        ObjectGC ogc = newObjGO.AddComponent<ObjectGC>();
        osc.LC = newObjGO.AddComponent<LinkController>();

        osc.ogc = ogc;
        ogc.osc = osc;

        //create public membrane;
        GameObject pubMemGO = new GameObject();
        pubMemGO.tag = "MEMBRANE";
        pubMemGO.name = "PublicMembrane";
        pubMemGO.transform.SetParent(newObjGO.transform, false);
        ogc.pubMem = pubMemGO.AddComponent<Membrane>();
        ogc.pubMem.pub = true;
        ogc.pubMem.parentObj = ogc;

        //create private membrane;
        GameObject privMemGO = new GameObject();
        privMemGO.tag = "MEMBRANE";
        privMemGO.name = "PrivateMembrane";
        privMemGO.transform.SetParent(ogc.transform, false);
        ogc.privMem = privMemGO.AddComponent<Membrane>();
        ogc.privMem.parentObj = ogc;

        //create nucleus;
        GameObject newNuc = new GameObject();
        newNuc.tag = "NUCLEUS";
        newNuc.name = "Nucleus";
        newNuc.transform.SetParent(ogc.transform, false);
        ogc.nucleus = newNuc.AddComponent<Nucleus>();
        ogc.nucleus.parentObj = ogc;


        return newObjGO;
    }

    public static GameObject NewFunctionDecl() {
        // create ExprListGC Container;
        GameObject fdGO = new GameObject();
        fdGO.tag = "FUNCTDECL";

        FunctionDeclSC fdsc = fdGO.AddComponent<FunctionDeclSC>();
        FunctionDeclGC fdgc = fdGO.AddComponent<FunctionDeclGC>();
        fdsc.LC = fdGO.AddComponent<LinkController>();

        fdsc.fdgc = fdgc;
        fdgc.fdsc = fdsc;

        GameObject IOGO = new GameObject();
        IOGO.name = "IO";
        IOGO.tag = "IO";
        IOGC newIOGC = IOGO.AddComponent<IOGC>();
        fdgc.ioFunct = newIOGC;
        newIOGC.parentFDGC = fdgc;
        IOGO.transform.SetParent(fdGO.transform, false);

        return fdGO;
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
        if (collider) {
            // ..... mesh colliders are creating invalid geometry when scaled to zero...;
            // ..... "cleaning the mesh failed"...;
            // add collider;

            MeshCollider col = (MeshCollider)polyGO.AddComponent(typeof(MeshCollider));
            col.sharedMesh = msh;
            basePoly.meshCollider = col;
        }

    }

    public static BoxCollider AddBoxCollider(GameObject passGO) {

        BoxCollider boxCol = passGO.AddComponent<BoxCollider>();
        boxCol.isTrigger = true;

        return boxCol;
    }

    public static BoundingBox NewBoundingBox() {
        GameObject boundingGO = new GameObject();
        AddBoxCollider(boundingGO);
        boundingGO.name = "BoundingBox";
        boundingGO.tag = "BOUNDINGBOX";

        BoundingBox bounding = boundingGO.AddComponent<BoundingBox>();
        bounding.boxCol = boundingGO.GetComponent<BoxCollider>();
        bounding.boxCol.isTrigger = true;

        return bounding;

    }

    public static Canvas AddCanvas(GameObject passGO, RenderMode passMode) {
        Canvas can = passGO.AddComponent<Canvas>();
        can.renderMode = passMode;

        passGO.AddComponent<CanvasScaler>();
        passGO.AddComponent<GraphicRaycaster>();

        return can;
    }

    public static TextBox NewText(string passText, bool mainF, int fontSize, TextAnchor align, bool addCanvas) {
        GameObject textBoxGO = new GameObject();
        TextBox textBox = textBoxGO.AddComponent<TextBox>();
        textBox.cam = GameObject.FindGameObjectWithTag("PRIMEENV").GetComponent<PrimeEnv>().cam;

        if (addCanvas) {
            Canvas can = AddCanvas(textBoxGO, RenderMode.WorldSpace);
            can.GetComponent<RectTransform>().pivot = new Vector2(0f, .5f);
            ContentSizeFitter csf = can.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        textBox.transform.Rotate(Vector3.right * 90f);
        textBox.tag = "TEXTBOX";

        Text text = textBoxGO.AddComponent<Text>();
        textBox.text = text;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.resizeTextMaxSize = 1000;
        text.resizeTextMinSize = 1;
        float fontMult;
        if (mainF) {
            text.font = Settings.mainFont;
            text.material = Settings.mainFontMat;
            text.color = Settings.mainFontColor;
            fontMult = Settings.mainSizeMult;
            if (Settings.Theme == "ZION") {
                Outline oL = textBoxGO.AddComponent<Outline>();
                oL.effectColor = Color.black;
                oL.effectDistance = new Vector2(8f, 8f);
            }
        }
        else {
            textBox.mainFont = false;
            text.font = Settings.secFont;
            text.material = Settings.mainFontMat;
            text.color = Settings.secFontColor;
            fontMult = Settings.secSizeMult;
        }
        text.alignment = align;
        textBox.Set(passText);
        text.fontSize = System.Convert.ToInt16((float)fontSize * fontMult * 10f);
        float sclr = 1f * Settings.globalScale;
        if (text.fontSize > 400)
            sclr = ((float)text.fontSize / 400f) * Settings.globalScale;

        textBox.transform.localScale = new Vector3(.01f * sclr, .01f * sclr, .01f * sclr);
        return textBox;
    }

}
