namespace PrimeCrypto

open System
open System.Numerics
open Trace

/// Pure functional Vector / Lattice Basis Reduction (Gauss 2D LLL) & LWE Intuition,
/// enriched with Prime AST expression trees, recursive coin stacks, and binary bit-math records.
module LatticeCrypto =

    type Vec2 = { x: int; y: int }

    let dot (u: Vec2) (v: Vec2) = u.x * v.x + u.y * v.y
    let normSq (u: Vec2) = dot u u
    let sub (u: Vec2) (v: Vec2) = { x = u.x - v.x; y = u.y - v.y }
    let scale (k: int) (u: Vec2) = { x = k * u.x; y = k * u.y }
    let det2 (u: Vec2) (v: Vec2) = abs (u.x * v.y - u.y * v.x)
    let fmtV (v: Vec2) = sprintf "(%d,%d)" v.x v.y

    /// Recursive Gauss 2D lattice reduction — creates real recursive coin stacks on LATTICE.gaussReduce!
    let gaussReduce (tr: Tracer) (b1: Vec2) (b2: Vec2) : Vec2 * Vec2 * (Vec2 * Vec2) list =
        let history = ResizeArray<Vec2 * Vec2>()

        let rec step u v =
            let (u, v) = if normSq v < normSq u then (v, u) else (u, v)
            history.Add((u, v))
            tr.Call(
                "LATTICE", "gaussReduce",
                sprintf "u=%s v=%s" (fmtV u) (fmtV v), fmtV u, toBits (bigint (normSq u)),
                "lattice_reduce",
                Map.ofList [ "u", box [ u.x; u.y ]; "v", box [ v.x; v.y ] ],
                fun () ->
                    let d_uv = dot u v
                    let n_u = normSq u
                    let mu = int (Math.Round(float d_uv / float n_u))
                    if mu = 0 then
                        ((u, v), sprintf "%s,%s" (fmtV u) (fmtV v), toBits (bigint n_u),
                         Map.ofList [ "r1", box [ u.x; u.y ]; "r2", box [ v.x; v.y ]; "det", box (det2 u v) ],
                         Some (mkBitOp "comp" "mu" 0 "0" 0 "det" (det2 u v) (sprintf "Shortest basis reached: %s, %s" (fmtV u) (fmtV v))))
                    else
                        let v' =
                            tr.Call(
                                "LATTICE", "muShift",
                                sprintf "v - %d*u" mu, fmtV v, toBits (bigint (abs mu)),
                                "lattice_step",
                                Map.ofList [ "u", box [ u.x; u.y ]; "v", box [ v.x; v.y ]; "mu", box mu ],
                                fun () ->
                                    let vn = sub v (scale mu u)
                                    (vn, fmtV vn, toBits (bigint (normSq vn)),
                                     Map.ofList [ "vNext", box [ vn.x; vn.y ]; "normSq", box (normSq vn) ],
                                     Some (mkBitOp "vecdot" "<u,v>" d_uv "|u|^2" n_u "mu" mu (sprintf "mu=round(%d/%d)=%d -> v'=%s" d_uv n_u mu (fmtV vn))))
                            )
                        let (r1, r2) = step u v'
                        ((r1, r2), sprintf "%s,%s" (fmtV r1) (fmtV r2), toBits (bigint (normSq r1)),
                         Map.ofList [ "r1", box [ r1.x; r1.y ]; "r2", box [ r2.x; r2.y ] ],
                         Some (mkBitOp "sub" "|v|^2" (normSq v) "|v'|^2" (normSq v') "drop" (normSq v - normSq v') (sprintf "Vector shrunk: %d -> %d" (normSq v) (normSq v'))))
            )

        let (r1, r2) = step b1 b2
        if det2 b1 b2 <> det2 r1 r2 then
            failwith "Lattice determinant was not preserved by Gauss reduction!"
        (r1, r2, history |> Seq.toList)

    let lweRoundTrip (tr: Tracer) (q: int) (s: Vec2) (a: Vec2) (err: int) (bit: int) : int * int =
        tr.Call(
            "LATTICE", "lweEncrypt",
            sprintf "bit=%d err=%d" bit err, string bit, toBits (bigint bit),
            "lwe_crypto",
            Map.ofList [ "q", box q; "bit", box bit; "err", box err ],
            fun () ->
                let inner = dot a s
                let b = ((inner + err + bit * (q / 2)) % q + q) % q
                let decoded =
                    tr.Call(
                        "LATTICE", "lweDecrypt",
                        sprintf "b=%d" b, string b, toBits (bigint b),
                        "lwe_crypto",
                        Map.ofList [ "b", box b; "q", box q ],
                        fun () ->
                            let diff = ((b - dot a s) % q + q) % q
                            let distHalf = abs (diff - q / 2)
                            let distZero = min diff (q - diff)
                            let m = if distHalf < distZero then 1 else 0
                            (m, string m, toBits (bigint m),
                             Map.ofList [ "diff", box diff; "decoded", box m ],
                             Some (mkBitOp "comp" "diff" diff "q/2" (q / 2) "bit" m (sprintf "Snap noisy diff=%d near q/2=%d -> bit %d" diff (q / 2) m)))
                    )
                if decoded <> bit then
                    failwithf "LWE round-trip failed: expected %d got %d" bit decoded
                ((b, decoded), sprintf "c=%d -> %d" b decoded, toBits (bigint b),
                 Map.ofList [ "cipher", box b; "decoded", box decoded; "noise", box err ],
                 Some (mkBitOp "xor" "<a,s>+e" (inner + err) "m*q/2" (bit * (q / 2)) "c" b (sprintf "LWE: (%d + %d + %d) mod %d = %d" inner err (bit * (q / 2)) q b)))
        )

    let runLatticeScene () : SceneTrace =
        let tr = Tracer()

        let (p, q, rhoSteps) =
            tr.Call(
                "FACTOR", "factorRSA",
                "N=3233", "3233", toBits 3233I,
                "compare_rsa",
                Map.ofList [ "n", box 3233 ],
                fun () ->
                    let (fp, fq, cyc) = PrimeRsa.factorPollardRho (Tracer()) 3233I
                    ((int fp, int fq, cyc.Length), sprintf "%O*%O" fp fq, toBits fp,
                     Map.ofList [ "n", box 3233; "p", box (int fp); "q", box (int fq); "steps", box cyc.Length ],
                     Some (mkBitOp "mod" "N" 3233 "p" (int fp) "q" (int fq) "Factoring splits 3233 = 53 * 61"))
            )

        let curveCheck =
            tr.Call(
                "ECDLP", "verifyCurveBarrier",
                "Q = 19*G", "ECDLP", "10011",
                "compare_ecc",
                Map.ofList [ "k", box 19; "barrier", box "Non-factoring group law" ],
                fun () ->
                    ("INTACT", "INTACT", "1",
                     Map.ofList [ "status", box "Immune to integer factoring"; "quantumThreat", box "Shor ECDLP" ],
                     Some (mkBitOp "ecdouble" "G" 10 "k" 19 "A" 85 "Discrete log Q=19*G has no integer factors"))
            )

        let b1 = { x = 23; y = 25 }
        let b2 = { x = 18; y = 19 }
        let (r1, r2, history) = gaussReduce tr b1 b2
        let (lweCipher, lweBit) = lweRoundTrip tr 97 { x = 11; y = 7 } { x = 19; y = 31 } 3 1

        let astGauss =
            node "gr_cmp" "comp" "mu == 0?" "shortest basis test" [
                node "gr_dot" "vecdot" "mu = <u,v>/|u|^2" "vector projection" [
                    node "gr_mul" "mult" "ux*vx + uy*vy" "inner product" []
                ]
                node "gr_shift" "call" "LATTICE.muShift" "v' = v - mu*u" [
                    node "gr_sub" "sub" "v - mu*u" "shrink vector" []
                ]
                node "gr_rec" "call" "LATTICE.gaussReduce" "recursive coin stack" []
            ]

        let astLwe =
            node "lwe_root" "mod" "(<a,s>+e+m*48)%97" "noisy lattice encode" [
                node "lwe_dot" "vecdot" "<a, s>" "19*11 + 31*7 = 426" []
                node "lwe_add" "add" "+ noise e + m*q/2" "add small error e=3" []
                node "lwe_dec" "call" "LATTICE.lweDecrypt" "snap to nearest vertex" []
            ]

        let modules : ModuleMeta list =
            [ { id = "FACTOR"; label = "FACTOR"
                nucleus =
                  [ { name = "N"; value = "3233"; bits = toBits 3233I }
                    { name = "p,q"; value = sprintf "%d,%d" p q; bits = toBits (bigint p) } ]
                functions =
                  [ { name = "factorRSA"; privacy = "public"; parameters = [ "N" ]
                      code = "let factorRSA N =\n  let (p, q) = factorRho N\n  (p, q)"
                      ast = node "fr_r" "mod" "(x^2+1) % 3233" "Pollard Rho split" [ node "fr_c" "comp" "gcd > 1?" "factor found: 53" [] ] }
                    { name = "breakPrivKey"; privacy = "private"; parameters = [ "e"; "p"; "q" ]
                      code = "let breakPrivKey e p q = modInverse e ((p-1I)*(q-1I))"
                      ast = node "bk_i" "modinv" "e^-1 mod phi" "d = 2753" [] } ] }
              { id = "ECDLP"; label = "ECDLP"
                nucleus =
                  [ { name = "group"; value = "E(F97)"; bits = toBits 97I }
                    { name = "status"; value = curveCheck; bits = "1" } ]
                functions =
                  [ { name = "verifyCurveBarrier"; privacy = "public"; parameters = [ "Q"; "G" ]
                      code = "let verifyCurveBarrier Q G =\n  // Q = k*G has no integer factors\n  \"INTACT\""
                      ast = node "ec_b" "ecadd" "Q = k * G" "curve group barrier" [ node "ec_c" "comp" "factor(Q)?" "not applicable" [] ] }
                    { name = "bsgsCost"; privacy = "private"; parameters = [ "n" ]
                      code = "let bsgsCost n = sqrt (float n) // O(2^(b/2))"
                      ast = node "bs_m" "mult" "O(2^(b/2))" "square-root barrier" [] } ] }
              { id = "LATTICE"; label = "LATTICE"
                nucleus =
                  [ { name = "b1"; value = fmtV b1; bits = toBits (bigint (normSq b1)) }
                    { name = "b2"; value = fmtV b2; bits = toBits (bigint (normSq b2)) }
                    { name = "det"; value = string (det2 b1 b2); bits = toBits (bigint (det2 b1 b2)) } ]
                functions =
                  [ { name = "gaussReduce"; privacy = "public"; parameters = [ "b1"; "b2" ]
                      code = "let rec gaussReduce u v =\n  let mu = round (dot u v / normSq u)\n  if mu = 0 then (u, v)\n  else gaussReduce (v - mu * u) u"
                      ast = astGauss }
                    { name = "lweEncrypt"; privacy = "public"; parameters = [ "a"; "s"; "err"; "bit" ]
                      code = "let lweEncrypt a s err bit =\n  (dot a s + err + bit * (q/2)) % q"
                      ast = astLwe }
                    { name = "lweDecrypt"; privacy = "public"; parameters = [ "b"; "a"; "s" ]
                      code = "let lweDecrypt b a s =\n  nearHalf ((b - dot a s) % q)"
                      ast = node "ld_cmp" "comp" "|diff-48| < |diff|" "nearest vertex snap" [ node "ld_sub" "sub" "b - <a,s>" "remove secret inner prod" [] ] }
                    { name = "muShift"; privacy = "private"; parameters = [ "u"; "v"; "mu" ]
                      code = "let private muShift u v mu = sub v (scale mu u)"
                      ast = node "ms_sub" "sub" "v - mu * u" "Gram-Schmidt integer shift" [ node "ms_mul" "mult" "mu * u" "scale short vec" [] ] } ] } ]

        let edges =
            [ [ "MAIN"; "main"; "FACTOR"; "factorRSA" ]
              [ "MAIN"; "main"; "ECDLP"; "verifyCurveBarrier" ]
              [ "MAIN"; "main"; "LATTICE"; "gaussReduce" ]
              [ "MAIN"; "main"; "LATTICE"; "lweEncrypt" ]
              [ "LATTICE"; "gaussReduce"; "LATTICE"; "muShift" ]
              [ "LATTICE"; "gaussReduce"; "LATTICE"; "gaussReduce" ] // recursive self-loop!
              [ "LATTICE"; "lweEncrypt"; "LATTICE"; "lweDecrypt" ] ]

        { scene = "lattice"
          title = "PRIME 2.0 // FACTORING vs. CURVES vs. LATTICE VECTORS"
          language = "F#"
          entryLabel = "COMPARE_MAIN"
          modules = modules
          edges = edges
          events = tr.Events
          summary =
            Map.ofList [
                "rsaN", box 3233; "rsaP", box p; "rsaQ", box q; "rhoSteps", box rhoSteps
                "initialBasis", box [ [ b1.x; b1.y ]; [ b2.x; b2.y ] ]
                "reducedBasis", box [ [ r1.x; r1.y ]; [ r2.x; r2.y ] ]
                "basisHistory", box (history |> List.map (fun (u, v) -> [ [ u.x; u.y ]; [ v.x; v.y ] ]))
                "det", box (det2 b1 b2)
                "lweCipher", box lweCipher; "lweDecodedBit", box lweBit
            ] }
