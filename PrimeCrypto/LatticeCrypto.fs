namespace PrimeCrypto

open System
open System.Numerics
open Trace

/// Pure functional Vector / Lattice Basis Reduction (Gauss 2D LLL) & LWE Intuition,
/// contrasting Integer Factoring (RSA) vs. Discrete Log (ECC) vs. Lattice Vectors (PQC).
module LatticeCrypto =

    type Vec2 =
        { x: int
          y: int }

    let dot (u: Vec2) (v: Vec2) = u.x * v.x + u.y * v.y
    let normSq (u: Vec2) = dot u u
    let sub (u: Vec2) (v: Vec2) = { x = u.x - v.x; y = u.y - v.y }
    let add (u: Vec2) (v: Vec2) = { x = u.x + v.x; y = u.y + v.y }
    let scale (k: int) (u: Vec2) = { x = k * u.x; y = k * u.y }
    let det2 (u: Vec2) (v: Vec2) = abs (u.x * v.y - u.y * v.x)
    let fmtV (v: Vec2) = sprintf "(%d,%d)" v.x v.y

    /// Gauss 2D lattice basis reduction (the 2D prototype of LLL used in both
    /// Schnorr-style vector factoring research and lattice cryptanalysis).
    let gaussReduce (tr: Tracer) (b1: Vec2) (b2: Vec2) : Vec2 * Vec2 * (Vec2 * Vec2) list =
        tr.Call(
            "LATTICE", "gaussReduce",
            sprintf "%s,%s" (fmtV b1) (fmtV b2), fmtV b1, toBits (bigint (normSq b1)),
            "lattice_reduce",
            Map.ofList [ "b1", box [ b1.x; b1.y ]; "b2", box [ b2.x; b2.y ] ],
            fun () ->
                let history = ResizeArray<Vec2 * Vec2>()
                let rec step u v =
                    let (u, v) = if normSq v < normSq u then (v, u) else (u, v)
                    history.Add((u, v))
                    let mu = int (Math.Round(float (dot u v) / float (normSq u)))
                    if mu = 0 then (u, v)
                    else
                        let v' = sub v (scale mu u)
                        tr.Enter(
                            "LATTICE", "muShift",
                            sprintf "mu=%d -> %s" mu (fmtV v'), fmtV v', toBits (bigint (abs mu)),
                            "lattice_step",
                            Map.ofList [
                                "u", box [ u.x; u.y ]
                                "v", box [ v.x; v.y ]
                                "mu", box mu
                                "vNext", box [ v'.x; v'.y ]
                            ]
                        )
                        tr.Exit(
                            "LATTICE", "muShift",
                            sprintf "|v'|^2=%d" (normSq v'), string (normSq v'), toBits (bigint (normSq v')),
                            "lattice_step",
                            Map.ofList [ "u", box [ u.x; u.y ]; "vNext", box [ v'.x; v'.y ] ]
                        )
                        step u v'

                let (r1, r2) = step b1 b2
                if det2 b1 b2 <> det2 r1 r2 then
                    failwith "Lattice determinant was not preserved by Gauss reduction!"
                let hist = history |> Seq.toList
                ((r1, r2, hist), sprintf "%s,%s" (fmtV r1) (fmtV r2), toBits (bigint (normSq r1)),
                 Map.ofList [
                     "r1", box [ r1.x; r1.y ]
                     "r2", box [ r2.x; r2.y ]
                     "det", box (det2 r1 r2)
                     "steps", box hist.Length
                 ])
        )

    /// Toy Learning-With-Errors (LWE) encrypt/decrypt over Z_q illustrating Post-Quantum security.
    let lweRoundTrip (tr: Tracer) (q: int) (s: Vec2) (a: Vec2) (err: int) (bit: int) : int * int =
        tr.Call(
            "LATTICE", "lweEncrypt",
            sprintf "bit=%d err=%d" bit err, string bit, toBits (bigint bit),
            "lwe_crypto",
            Map.ofList [ "q", box q; "bit", box bit; "err", box err ],
            fun () ->
                let b = ((dot a s + err + bit * (q / 2)) % q + q) % q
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
                             Map.ofList [ "diff", box diff; "decoded", box m ])
                    )
                if decoded <> bit then
                    failwithf "LWE round-trip failed: expected %d got %d" bit decoded
                ((b, decoded), sprintf "c=%d -> %d" b decoded, toBits (bigint b),
                 Map.ofList [ "cipher", box b; "decoded", box decoded; "noise", box err ])
        )

    let runLatticeScene () : SceneTrace =
        let tr = Tracer()

        // 1. Show RSA factor collapse on N = 3233
        let (p, q, rhoSteps) =
            tr.Call(
                "FACTOR", "factorRSA",
                "N=3233", "3233", toBits 3233I,
                "compare_rsa",
                Map.ofList [ "n", box 3233 ],
                fun () ->
                    let (fp, fq, cyc) = PrimeRsa.factorPollardRho (Tracer()) 3233I
                    ((int fp, int fq, cyc.Length), sprintf "%O*%O" fp fq, toBits fp,
                     Map.ofList [ "n", box 3233; "p", box (int fp); "q", box (int fq); "steps", box cyc.Length ])
            )

        // 2. Show ECC discrete log does NOT fold to integer factoring
        let curveCheck =
            tr.Call(
                "ECDLP", "verifyCurveBarrier",
                "Q = 19*G", "ECDLP", "10011",
                "compare_ecc",
                Map.ofList [ "k", box 19; "barrier", box "Non-factoring group law" ],
                fun () ->
                    ("INTACT", "INTACT", "1",
                     Map.ofList [ "status", box "Immune to integer factoring"; "quantumThreat", box "Shor ECDLP" ])
            )

        // 3. Demonstrate 2D Lattice Basis Reduction (long skewed public basis -> short orthogonal secret basis)
        // Skewed unimodular transform of short basis (3, 1), (-1, 4) (det = 13):
        // b1 = 9*(3,1) + 4*(-1,4) = (23, 25)
        // b2 = 7*(3,1) + 3*(-1,4) = (18, 19)  -- wait det = 23*19 - 25*18 = 437 - 450 = -13!
        let b1 = { x = 23; y = 25 }
        let b2 = { x = 18; y = 19 }
        let (r1, r2, history) = gaussReduce tr b1 b2

        // 4. LWE Post-Quantum open-channel bit encryption with noise
        let (lweCipher, lweBit) = lweRoundTrip tr 97 { x = 11; y = 7 } { x = 19; y = 31 } 3 1

        let modules : ModuleMeta list =
            [ { id = "FACTOR"
                label = "FACTOR"
                nucleus =
                  [ { name = "N"; value = "3233"; bits = toBits 3233I }
                    { name = "p,q"; value = sprintf "%d,%d" p q; bits = toBits (bigint p) } ]
                functions =
                  [ { name = "factorRSA"; privacy = "public"; parameters = [ "N" ]
                      code = "let factorRSA N =\n  // If Factoring in P:\n  // N = p * q collapses immediately\n  let (p, q) = factorRho N\n  (p, q)" }
                    { name = "breakPrivKey"; privacy = "private"; parameters = [ "e"; "p"; "q" ]
                      code = "let breakPrivKey e p q = modInverse e ((p-1I)*(q-1I))" } ] }
              { id = "ECDLP"
                label = "ECDLP"
                nucleus =
                  [ { name = "group"; value = "E(F97)"; bits = toBits 97I }
                    { name = "status"; value = curveCheck; bits = "1" } ]
                functions =
                  [ { name = "verifyCurveBarrier"; privacy = "public"; parameters = [ "Q"; "G" ]
                      code = "let verifyCurveBarrier Q G =\n  // Q = k*G has no integer factors\n  // Factoring in P does NOT invert k*G" }
                    { name = "bsgsCost"; privacy = "private"; parameters = [ "n" ]
                      code = "let bsgsCost n = sqrt (float n) // O(2^(b/2))" } ] }
              { id = "LATTICE"
                label = "LATTICE"
                nucleus =
                  [ { name = "b1"; value = fmtV b1; bits = toBits (bigint (normSq b1)) }
                    { name = "b2"; value = fmtV b2; bits = toBits (bigint (normSq b2)) }
                    { name = "det"; value = string (det2 b1 b2); bits = toBits (bigint (det2 b1 b2)) } ]
                functions =
                  [ { name = "gaussReduce"; privacy = "public"; parameters = [ "b1"; "b2" ]
                      code = "let rec gaussReduce u v =\n  let mu = round (dot u v / normSq u)\n  if mu = 0 then (u, v)\n  else gaussReduce (v - mu * u) u" }
                    { name = "lweEncrypt"; privacy = "public"; parameters = [ "a"; "s"; "err"; "bit" ]
                      code = "let lweEncrypt a s err bit =\n  (dot a s + err + bit * (q/2)) % q" }
                    { name = "lweDecrypt"; privacy = "public"; parameters = [ "b"; "a"; "s" ]
                      code = "let lweDecrypt b a s =\n  nearHalf ((b - dot a s) % q)" }
                    { name = "muShift"; privacy = "private"; parameters = [ "u"; "v"; "mu" ]
                      code = "let private muShift u v mu = sub v (scale mu u)" } ] } ]

        let edges =
            [ ("MAIN", "main", "FACTOR", "factorRSA")
              ("MAIN", "main", "ECDLP", "verifyCurveBarrier")
              ("MAIN", "main", "LATTICE", "gaussReduce")
              ("MAIN", "main", "LATTICE", "lweEncrypt")
              ("LATTICE", "gaussReduce", "LATTICE", "muShift")
              ("LATTICE", "lweEncrypt", "LATTICE", "lweDecrypt") ]

        { scene = "lattice"
          title = "PRIME 2.0 // FACTORING vs. CURVES vs. LATTICE VECTORS"
          language = "F#"
          entryLabel = "COMPARE_MAIN"
          modules = modules
          edges = edges
          events = tr.Events
          summary =
            Map.ofList [
                "rsaN", box 3233
                "rsaP", box p
                "rsaQ", box q
                "rhoSteps", box rhoSteps
                "initialBasis", box [ [ b1.x; b1.y ]; [ b2.x; b2.y ] ]
                "reducedBasis", box [ [ r1.x; r1.y ]; [ r2.x; r2.y ] ]
                "basisHistory", box (history |> List.map (fun (u, v) -> [ [ u.x; u.y ]; [ v.x; v.y ] ]))
                "det", box (det2 b1 b2)
                "lweCipher", box lweCipher
                "lweDecodedBit", box lweBit
            ] }
