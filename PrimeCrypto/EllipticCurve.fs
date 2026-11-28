namespace PrimeCrypto

open System.Numerics
open Trace

/// Pure functional Finite-Field Elliptic Curve Cryptography (ECC) & ECDH key exchange,
/// enriched with Prime AST expression trees, recursive scalarMul coin stacks, and bit-math payloads.
module EllipticCurve =

    type CurveParams = { p: bigint; a: bigint; b: bigint }

    type ECPoint =
        | Infinity
        | Point of bigint * bigint

    let formatPoint = function
        | Infinity -> "O"
        | Point (x, y) -> sprintf "(%O,%O)" x y

    let pointBits = function
        | Infinity -> "0"
        | Point (x, y) -> toBits x + ":" + toBits y

    let norm (p: bigint) (x: bigint) : bigint = ((x % p) + p) % p
    let modAdd (p: bigint) (x: bigint) (y: bigint) : bigint = norm p (x + y)
    let modSub (p: bigint) (x: bigint) (y: bigint) : bigint = norm p (x - y)
    let modMul (p: bigint) (x: bigint) (y: bigint) : bigint = norm p (x * y)

    let private extGcd (a: bigint) (b: bigint) : bigint * bigint * bigint =
        let rec loop r0 r1 s0 s1 t0 t1 =
            if r1 = 0I then (r0, s0, t0)
            else
                let q = r0 / r1
                loop r1 (r0 - q * r1) s1 (s0 - q * s1) t1 (t0 - q * t1)
        loop a b 1I 0I 0I 1I

    let modInv (tr: Tracer) (p: bigint) (a: bigint) : bigint =
        let a' = norm p a
        tr.Call(
            "FIELD", "modInv",
            sprintf "%O^-1 mod %O" a' p, string a', toBits a',
            "field_inv",
            Map.ofList [ "a", box (int a'); "p", box (int p) ],
            fun () ->
                let (g, x, _) = extGcd a' p
                if g <> 1I then failwithf "Non-invertible element %O mod %O" a' p
                let inv = norm p x
                (inv, string inv, toBits inv, Map.ofList [ "a", box (int a'); "inv", box (int inv); "p", box (int p) ],
                 Some (mkBitOp "modinv" "a" (int a') "p" (int p) "a^-1" (int inv) (sprintf "%O * %O = 1 (mod %O)" a' inv p)))
        )

    let isOnCurve (c: CurveParams) (pt: ECPoint) : bool =
        match pt with
        | Infinity -> true
        | Point (x, y) ->
            modMul c.p y y = norm c.p (x * x * x + c.a * x + c.b)

    let pointDouble (tr: Tracer) (c: CurveParams) (pt: ECPoint) : ECPoint =
        tr.Call(
            "CURVE", "pointDouble",
            sprintf "2*%s" (formatPoint pt), formatPoint pt, pointBits pt,
            "ecc_double",
            Map.ofList [ "pt", box (formatPoint pt) ],
            fun () ->
                match pt with
                | Infinity -> (Infinity, "O", "0", Map.ofList [ "op", box "double"; "result", box "O" ], None)
                | Point (_, y1) when y1 = 0I -> (Infinity, "O", "0", Map.ofList [ "op", box "double"; "result", box "O" ], None)
                | Point (x1, y1) ->
                    let num = norm c.p (3I * x1 * x1 + c.a)
                    let den = norm c.p (2I * y1)
                    let invDen = modInv tr c.p den
                    let lam = modMul c.p num invDen
                    let x3 = norm c.p (lam * lam - 2I * x1)
                    let y3 = norm c.p (lam * (x1 - x3) - y1)
                    let res = Point (x3, y3)
                    (res, formatPoint res, pointBits res,
                     Map.ofList [ "op", box "double"; "p1", box [ int x1; int y1 ]; "slope", box (int lam); "result", box [ int x3; int y3 ] ],
                     Some (mkBitOp "ecdouble" "lam" (int lam) "x1" (int x1) "x3" (int x3) (sprintf "Tangent lam=%O -> 2P=(%O,%O)" lam x3 y3)))
        )

    let pointAdd (tr: Tracer) (c: CurveParams) (p1: ECPoint) (p2: ECPoint) : ECPoint =
        tr.Call(
            "CURVE", "pointAdd",
            sprintf "%s+%s" (formatPoint p1) (formatPoint p2), formatPoint p1, pointBits p1,
            "ecc_add",
            Map.ofList [ "p1", box (formatPoint p1); "p2", box (formatPoint p2) ],
            fun () ->
                match (p1, p2) with
                | Infinity, q -> (q, formatPoint q, pointBits q, Map.ofList [ "op", box "identity" ], None)
                | p, Infinity -> (p, formatPoint p, pointBits p, Map.ofList [ "op", box "identity" ], None)
                | Point (x1, y1), Point (x2, y2) when x1 = x2 && norm c.p (y1 + y2) = 0I ->
                    (Infinity, "O", "0", Map.ofList [ "op", box "inverse"; "result", box "O" ], None)
                | Point (x1, y1), Point (x2, y2) when x1 = x2 && y1 = y2 ->
                    let res = pointDouble tr c p1
                    (res, formatPoint res, pointBits res, Map.ofList [ "op", box "double_redirect" ], None)
                | Point (x1, y1), Point (x2, y2) ->
                    let num = modSub c.p y2 y1
                    let den = modSub c.p x2 x1
                    let invDen = modInv tr c.p den
                    let lam = modMul c.p num invDen
                    let x3 = norm c.p (lam * lam - x1 - x2)
                    let y3 = norm c.p (lam * (x1 - x3) - y1)
                    let res = Point (x3, y3)
                    (res, formatPoint res, pointBits res,
                     Map.ofList [ "op", box "add"; "p1", box [ int x1; int y1 ]; "p2", box [ int x2; int y2 ]; "slope", box (int lam); "result", box [ int x3; int y3 ] ],
                     Some (mkBitOp "ecadd" "lam" (int lam) "x2" (int x2) "x3" (int x3) (sprintf "Chord lam=%O -> P+Q=(%O,%O)" lam x3 y3)))
        )

    /// Recursive double-and-add scalar multiplication: creates true recursive coin stacks on CURVE.scalarMul!
    let scalarMul (tr: Tracer) (c: CurveParams) (k: bigint) (g: ECPoint) : ECPoint * (int * int) list =
        let path = ResizeArray<int * int>()
        let record pt =
            match pt with
            | Point (x, y) -> path.Add((int x, int y))
            | Infinity -> ()

        let rec step (n: bigint) (acc: ECPoint) (addend: ECPoint) : ECPoint =
            tr.Call(
                "CURVE", "scalarMul",
                sprintf "k=%O (%s)" n (toBits n), sprintf "k=%O" n, toBits n,
                "ecc_scalar",
                Map.ofList [ "k", box (int n); "kBits", box (toBits n) ],
                fun () ->
                    if n = 0I then
                        (acc, formatPoint acc, pointBits acc, Map.ofList [ "done", box true ],
                         Some (mkBitOp "comp" "k" 0 "0" 0 "Q" (match acc with Point(x,_) -> int x | Infinity -> 0) "k == 0 -> return Q"))
                    else
                        let lsb = int (n &&& 1I)
                        let acc' =
                            if lsb = 1 then
                                let r = pointAdd tr c acc addend
                                record r
                                r
                            else acc
                        let addend' =
                            if (n >>> 1) > 0I then pointDouble tr c addend
                            else addend
                        let res = step (n >>> 1) acc' addend'
                        (res, formatPoint res, pointBits res,
                         Map.ofList [ "k", box (int n); "lsb", box lsb ],
                         Some (mkBitOp "bitshift" "k" (int n) "bit" lsb "k>>1" (int (n >>> 1)) (sprintf "LSB=%d -> %s + double" lsb (if lsb=1 then "pointAdd" else "skip"))))
            )

        let res = step k Infinity g
        (res, path |> Seq.toList)

    let allCurvePoints (c: CurveParams) : (int * int) list =
        [ for x in 0I .. c.p - 1I do
            let rhs = norm c.p (x * x * x + c.a * x + c.b)
            for y in 0I .. c.p - 1I do
                if (y * y) % c.p = rhs then yield (int x, int y) ]

    let runEccScene () : SceneTrace =
        let tr = Tracer()
        let curve = { p = 97I; a = 2I; b = 3I }
        let pts = allCurvePoints curve

        let pureDouble (pt: ECPoint) =
            match pt with
            | Infinity -> Infinity
            | Point (_, y) when y = 0I -> Infinity
            | Point (x, y) ->
                let (_, inv, _) = extGcd (norm curve.p (2I * y)) curve.p
                let lam = modMul curve.p (norm curve.p (3I * x * x + curve.a)) (norm curve.p inv)
                let x3 = norm curve.p (lam * lam - 2I * x)
                let y3 = norm curve.p (lam * (x - x3) - y)
                Point (x3, y3)
        let pureAdd p1 p2 =
            match p1, p2 with
            | Infinity, q -> q
            | p, Infinity -> p
            | Point (x1, y1), Point (x2, y2) when x1 = x2 && norm curve.p (y1 + y2) = 0I -> Infinity
            | Point (x1, y1), Point (x2, y2) when x1 = x2 && y1 = y2 -> pureDouble p1
            | Point (x1, y1), Point (x2, y2) ->
                let (_, inv, _) = extGcd (modSub curve.p x2 x1) curve.p
                let lam = modMul curve.p (modSub curve.p y2 y1) (norm curve.p inv)
                let x3 = norm curve.p (lam * lam - x1 - x2)
                let y3 = norm curve.p (lam * (x1 - x3) - y1)
                Point (x3, y3)
        let pointOrder g =
            let rec go k cur =
                if cur = Infinity then k
                elif k > 200 then k
                else go (k + 1) (pureAdd cur g)
            go 1 g

        let (gx, gy, order) =
            pts
            |> List.map (fun (x, y) -> (x, y, pointOrder (Point (bigint x, bigint y))))
            |> List.sortByDescending (fun (_, _, o) -> o)
            |> List.head

        let g = Point (bigint gx, bigint gy)
        if not (isOnCurve curve g) then failwith "Generator G is not on curve!"

        let alicePriv = 19I
        let bobPriv = 27I
        let msg = 106I

        let (alicePub, alicePath, bobPub, bobPath, sharedA, _, cipher, recovered) =
            tr.Call(
                "ECDH", "eciesSend",
                sprintf "msg=%O" msg, string msg, toBits msg,
                "ecdh_exchange",
                Map.ofList [ "msg", box (int msg); "stage", box "init" ],
                fun () ->
                    let (aPub, aPath) =
                        tr.Call(
                            "ECDH", "alicePub",
                            sprintf "a=%O" alicePriv, string alicePriv, toBits alicePriv,
                            "ecdh_alice",
                            Map.ofList [ "priv", box (int alicePriv) ],
                            fun () ->
                                let (pt, path) = scalarMul tr curve alicePriv g
                                ((pt, path), formatPoint pt, pointBits pt, Map.ofList [ "alicePub", box (formatPoint pt) ], None)
                        )
                    let (bPub, bPath) =
                        tr.Call(
                            "ECDH", "bobPub",
                            sprintf "b=%O" bobPriv, string bobPriv, toBits bobPriv,
                            "ecdh_bob",
                            Map.ofList [ "priv", box (int bobPriv) ],
                            fun () ->
                                let (pt, path) = scalarMul tr curve bobPriv g
                                ((pt, path), formatPoint pt, pointBits pt, Map.ofList [ "bobPub", box (formatPoint pt) ], None)
                        )
                    let (sA, _) =
                        tr.Call(
                            "ECDH", "sharedSecret",
                            "a*B", formatPoint bPub, pointBits bPub,
                            "ecdh_shared",
                            Map.ofList [ "who", box "Alice" ],
                            fun () ->
                                let (pt, path) = scalarMul tr curve alicePriv bPub
                                ((pt, path), formatPoint pt, pointBits pt, Map.ofList [ "who", box "Alice"; "shared", box (formatPoint pt) ], None)
                        )
                    let (sB, _) =
                        tr.Call(
                            "ECDH", "sharedSecret",
                            "b*A", formatPoint aPub, pointBits aPub,
                            "ecdh_shared",
                            Map.ofList [ "who", box "Bob" ],
                            fun () ->
                                let (pt, path) = scalarMul tr curve bobPriv aPub
                                ((pt, path), formatPoint pt, pointBits pt, Map.ofList [ "who", box "Bob"; "shared", box (formatPoint pt) ], None)
                        )

                    if sA <> sB then
                        failwithf "ECDH shared secret mismatch: Alice=%s Bob=%s" (formatPoint sA) (formatPoint sB)

                    let sx = match sA with Point (x, _) -> x | Infinity -> 0I
                    let mask = ((sx * 73I + 19I) % 256I)
                    let c = msg ^^^ mask
                    let m' = c ^^^ mask
                    if m' <> msg then failwith "ECIES XOR round-trip failed!"

                    ((aPub, aPath, bPub, bPath, sA, sB, c, m'),
                     sprintf "S=%s c=%O" (formatPoint sA) c,
                     toBits c,
                     Map.ofList [ "shared", box (formatPoint sA); "cipher", box (int c); "recovered", box (int m') ],
                     Some (mkBitOp "xor" "msg" (int msg) "mask" (int mask) "cipher" (int c) (sprintf "XOR mask: %O ^^^ %O = %O" msg mask c)))
            )

        // Authentic Prime AST expression trees for ECC modules
        let astPointDouble =
            node "pd_root" "ecdouble" "lam = (3x^2+a)/(2y)" "tangent slope mod 97" [
                node "pd_num" "add" "3*x^2 + a" "numerator" [
                    node "pd_sq" "mult" "x * x" "field square" []
                ]
                node "pd_inv" "modinv" "modInv(2*y, 97)" "field inverse" []
                node "pd_x3" "sub" "lam^2 - 2*x" "new x3 mod 97" []
                node "pd_y3" "sub" "lam*(x-x3) - y" "reflect across x-axis" []
            ]

        let astPointAdd =
            node "pa_root" "ecadd" "lam = (y2-y1)/(x2-x1)" "chord slope mod 97" [
                node "pa_dy" "sub" "y2 - y1" "delta y" []
                node "pa_dx" "modinv" "modInv(x2-x1, 97)" "inverse delta x" []
                node "pa_x3" "sub" "lam^2 - x1 - x2" "third intersection x3" []
                node "pa_y3" "sub" "lam*(x1-x3) - y1" "reflect to P+Q" []
            ]

        let astScalarMul =
            node "sm_cmp" "comp" "k == 0?" "termination test" [
                node "sm_bit" "bitshift" "k &&& 1 ; k>>1" "peel LSB bit" [
                    node "sm_add" "call" "CURVE.pointAdd" "if bit=1: acc + P" []
                    node "sm_dbl" "call" "CURVE.pointDouble" "always: P <- 2P" []
                    node "sm_rec" "call" "CURVE.scalarMul" "recursive coin stack" []
                ]
            ]

        let astModInv =
            node "fi_root" "modinv" "extGcd(a, p)" "Bezout a*x = 1 mod 97" [
                node "fi_sub" "sub" "t - q * newT" "quotient reduction" []
                node "fi_mod" "mod" "(x % p + p) % p" "positive residue" []
            ]

        let astEcies =
            node "ec_root" "xor" "msg ^^^ mask(S)" "bit-by-bit stream cipher" [
                node "ec_a" "call" "ECDH.alicePub" "A = 19 * G" []
                node "ec_b" "call" "ECDH.bobPub" "B = 27 * G" []
                node "ec_s" "call" "ECDH.sharedSecret" "S = a*B = b*A" []
            ]

        let modules : ModuleMeta list =
            [ { id = "ECDH"; label = "ECDH"
                nucleus =
                  [ { name = "alicePriv"; value = string alicePriv; bits = toBits alicePriv }
                    { name = "bobPriv"; value = string bobPriv; bits = toBits bobPriv }
                    { name = "msg"; value = string msg; bits = toBits msg } ]
                functions =
                  [ { name = "eciesSend"; privacy = "public"; parameters = [ "msg" ]
                      code = "let eciesSend msg =\n  let A = scalarMul alicePriv G\n  let B = scalarMul bobPriv G\n  let S = scalarMul alicePriv B\n  msg ^^^ deriveMask S"
                      ast = astEcies }
                    { name = "alicePub"; privacy = "public"; parameters = [ "a" ]
                      code = "let alicePub a = Curve.scalarMul a G"
                      ast = node "ap_c" "call" "CURVE.scalarMul" "19 * G" [ astScalarMul ] }
                    { name = "bobPub"; privacy = "public"; parameters = [ "b" ]
                      code = "let bobPub b = Curve.scalarMul b G"
                      ast = node "bp_c" "call" "CURVE.scalarMul" "27 * G" [ astScalarMul ] }
                    { name = "sharedSecret"; privacy = "public"; parameters = [ "priv"; "pub" ]
                      code = "let sharedSecret priv pub = Curve.scalarMul priv pub"
                      ast = node "ss_c" "call" "CURVE.scalarMul" "a*B == b*A" [ astScalarMul ] }
                    { name = "deriveMask"; privacy = "private"; parameters = [ "S" ]
                      code = "let private deriveMask (Point(x,_)) = (x * 73I + 19I) % 256I"
                      ast = node "dm_m" "mod" "(x*73 + 19) % 256" "KDF mask" [ node "dm_mul" "mult" "x * 73" "mix" []; node "dm_add" "add" "+ 19" "offset" [] ] } ] }
              { id = "CURVE"; label = "CURVE"
                nucleus =
                  [ { name = "G"; value = formatPoint g; bits = pointBits g }
                    { name = "order"; value = string order; bits = toBits (bigint order) }
                    { name = "a,b"; value = "2,3"; bits = "10:11" } ]
                functions =
                  [ { name = "scalarMul"; privacy = "public"; parameters = [ "k"; "P" ]
                      code = "let rec scalarMul k acc P =\n  if k = 0I then acc\n  else\n    let acc' = if k &&& 1I = 1I then pointAdd acc P else acc\n    scalarMul (k >>> 1) acc' (pointDouble P)"
                      ast = astScalarMul }
                    { name = "pointAdd"; privacy = "public"; parameters = [ "P"; "Q" ]
                      code = "let pointAdd (x1,y1) (x2,y2) =\n  let lam = (y2 - y1) * modInv (x2 - x1)\n  let x3  = lam*lam - x1 - x2\n  (x3, lam*(x1 - x3) - y1)"
                      ast = astPointAdd }
                    { name = "pointDouble"; privacy = "public"; parameters = [ "P" ]
                      code = "let pointDouble (x1,y1) =\n  let lam = (3*x1*x1 + a) * modInv (2*y1)\n  let x3  = lam*lam - 2*x1\n  (x3, lam*(x1 - x3) - y1)"
                      ast = astPointDouble }
                    { name = "isOnCurve"; privacy = "private"; parameters = [ "P" ]
                      code = "let isOnCurve (x,y) = (y*y) % p = (x*x*x + a*x + b) % p"
                      ast = node "ioc" "comp" "y^2 == x^3+ax+b" "curve membership" [] } ] }
              { id = "FIELD"; label = "FIELD"
                nucleus =
                  [ { name = "p"; value = string curve.p; bits = toBits curve.p }
                    { name = "#E"; value = string (pts.Length + 1); bits = toBits (bigint (pts.Length + 1)) } ]
                functions =
                  [ { name = "modInv"; privacy = "public"; parameters = [ "a"; "p" ]
                      code = "let modInv a p =\n  let (_, x, _) = extGcd a p\n  ((x % p) + p) % p"
                      ast = astModInv }
                    { name = "modMul"; privacy = "public"; parameters = [ "x"; "y" ]
                      code = "let modMul x y = ((x * y) % p + p) % p"
                      ast = node "mm_mod" "mod" "(x * y) % 97" "field mul" [ node "mm_mul" "mult" "x * y" "product" [] ] }
                    { name = "modAdd"; privacy = "private"; parameters = [ "x"; "y" ]
                      code = "let modAdd x y = ((x + y) % p + p) % p"
                      ast = node "ma_add" "add" "(x + y) % 97" "field add" [] }
                    { name = "modSub"; privacy = "private"; parameters = [ "x"; "y" ]
                      code = "let modSub x y = ((x - y) % p + p) % p"
                      ast = node "ms_sub" "sub" "(x - y) % 97" "field sub" [] } ] } ]

        let edges =
            [ [ "MAIN"; "main"; "ECDH"; "eciesSend" ]
              [ "ECDH"; "eciesSend"; "ECDH"; "alicePub" ]
              [ "ECDH"; "eciesSend"; "ECDH"; "bobPub" ]
              [ "ECDH"; "eciesSend"; "ECDH"; "sharedSecret" ]
              [ "ECDH"; "alicePub"; "CURVE"; "scalarMul" ]
              [ "ECDH"; "bobPub"; "CURVE"; "scalarMul" ]
              [ "ECDH"; "sharedSecret"; "CURVE"; "scalarMul" ]
              [ "CURVE"; "scalarMul"; "CURVE"; "pointAdd" ]
              [ "CURVE"; "scalarMul"; "CURVE"; "pointDouble" ]
              [ "CURVE"; "scalarMul"; "CURVE"; "scalarMul" ] // recursive self-loop!
              [ "CURVE"; "pointAdd"; "FIELD"; "modInv" ]
              [ "CURVE"; "pointDouble"; "FIELD"; "modInv" ] ]

        let ptToList = function Point (x, y) -> [ int x; int y ] | Infinity -> [ 0; 0 ]

        { scene = "ecc"
          title = "PRIME 2.0 // F# ELLIPTIC CURVE CRYPTOGRAPHY (ECDH)"
          language = "F#"
          entryLabel = "ECC_MAIN"
          modules = modules
          edges = edges
          events = tr.Events
          summary =
            Map.ofList [
                "p", box (int curve.p); "a", box (int curve.a); "b", box (int curve.b)
                "groupSize", box (pts.Length + 1); "generatorOrder", box order
                "G", box [ gx; gy ]
                "alicePriv", box (int alicePriv); "bobPriv", box (int bobPriv)
                "alicePub", box (ptToList alicePub); "bobPub", box (ptToList bobPub)
                "sharedSecret", box (ptToList sharedA)
                "alicePath", box (alicePath |> List.map (fun (x, y) -> [ x; y ]))
                "bobPath", box (bobPath |> List.map (fun (x, y) -> [ x; y ]))
                "msg", box (int msg); "cipher", box (int cipher); "recovered", box (int recovered)
                "curvePoints", box (pts |> List.map (fun (x, y) -> [ x; y ]))
            ] }
