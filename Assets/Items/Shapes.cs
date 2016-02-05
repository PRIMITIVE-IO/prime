using UnityEngine;
using System.Collections;

public static class Shapes {

    // regular polygons;
    public static Polygon cylinder;
    public static Polygon tri;
    public static Polygon quad;
    public static Polygon hex;

    public static void InitShapes() {

        cylinder = Items.NewPoly(false);
        cylinder.DrawCirc(1f, 1f, 1f);
        cylinder.gameObject.SetActive(false);

        tri = Items.NewPoly(false);
        tri.DrawRegPoly(1f, 3, 0f, 1f);
        tri.gameObject.SetActive(false);

        quad = Items.NewPoly(false);
        quad.DrawRegPoly(1f / Mathf.Sqrt(2f), 4, Mathf.PI * .25f, 1f);
        quad.gameObject.SetActive(false);

        hex = Items.NewPoly(false);
        hex.DrawRegPoly(1f, 6, Mathf.PI / 6f, 1f);
        hex.gameObject.SetActive(false);

    }


}
