namespace PrimeCrypto

open System
open System.IO
open Trace

module Program =

    [<EntryPoint>]
    let main argv =
        let outDir =
            if argv.Length > 0 then argv.[0]
            else Path.Combine(Directory.GetCurrentDirectory(), "..", "visualizer", "traces")

        Directory.CreateDirectory(outDir) |> ignore

        printfn "=== PrimeCrypto (F#) Execution & Verification ==="

        let rsa = PrimeRsa.runRsaScene ()
        let rsaPath = Path.Combine(outDir, "trace_rsa.json")
        File.WriteAllText(rsaPath, serializeScene rsa)
        printfn "[OK] RSA Scene: %d trace events -> %s" rsa.events.Length rsaPath
        printfn "     p=%O q=%O N=%O e=%O d=%O msg=%O cipher=%O recovered=%O"
            rsa.summary.["p"] rsa.summary.["q"] rsa.summary.["n"]
            rsa.summary.["e"] rsa.summary.["d"] rsa.summary.["msg"]
            rsa.summary.["cipher"] rsa.summary.["recovered"]

        let ecc = EllipticCurve.runEccScene ()
        let eccPath = Path.Combine(outDir, "trace_ecc.json")
        File.WriteAllText(eccPath, serializeScene ecc)
        printfn "[OK] ECC Scene: %d trace events -> %s" ecc.events.Length eccPath
        printfn "     F_%O #E=%O ord(G)=%O G=%O A=%O B=%O S=%O msg=%O cipher=%O"
            ecc.summary.["p"] ecc.summary.["groupSize"] ecc.summary.["generatorOrder"]
            ecc.summary.["G"] ecc.summary.["alicePub"] ecc.summary.["bobPub"]
            ecc.summary.["sharedSecret"] ecc.summary.["msg"] ecc.summary.["cipher"]

        let lat = LatticeCrypto.runLatticeScene ()
        let latPath = Path.Combine(outDir, "trace_lattice.json")
        File.WriteAllText(latPath, serializeScene lat)
        printfn "[OK] Lattice Scene: %d trace events -> %s" lat.events.Length latPath
        printfn "     RSA factor=%O*%O (%O rho steps) | Lattice det=%O | LWE cipher=%O decoded=%O"
            lat.summary.["rsaP"] lat.summary.["rsaQ"] lat.summary.["rhoSteps"]
            lat.summary.["det"] lat.summary.["lweCipher"] lat.summary.["lweDecodedBit"]

        0
