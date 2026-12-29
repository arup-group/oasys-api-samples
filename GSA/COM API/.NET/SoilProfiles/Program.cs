using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Oasys.Gsa.DotNetHelpers;

namespace SoilProfiles
{
    internal static class Program
    {
        private const int SoilLevelTop = 6000102;
        private const int SoilETop = 6000104;
        private const int SoilEBottom = 6000105;
        private const int SoilPoisson = 6000106;

        private static int Main(string[] args)
        {
            if (args.Length > 1)
            {
                Console.Error.WriteLine("Usage: SoilProfiles.exe [model.gwb]");
                return 1;
            }

            try
            {
                string modelPath =
                    args.Length == 1
                        ? args[0]
                        : Path.GetFullPath(
                            Path.Combine(
                                AppDomain.CurrentDomain.BaseDirectory,
                                @"..\..\..\..\raft_example.gwb"
                            )
                        );
                if (Process.GetProcessesByName("GSA").Length != 0)
                    throw new InvalidOperationException(
                        "Close running GSA instances before running this sample."
                    );

                string filePath = Path.Combine(
                    Path.GetTempPath(),
                    "gsa-soil-" + Guid.NewGuid() + ".gwb"
                );
                File.Copy(modelPath, filePath);
                try
                {
                    GsaComUtil gsa = new GsaComUtil();
                    if (gsa.GsaOpenFile(ref filePath) != 0)
                        throw new InvalidOperationException("GSA could not open the model.");

                    try
                    {
                        int highest = Convert.ToInt32(
                            gsa.GsaObj().GwaCommand("HIGHEST,SOIL_PROFILE")
                        );
                        for (int profile = 1; profile <= highest; profile++)
                        {
                            if (
                                Convert.ToInt32(
                                    gsa.GsaObj().GwaCommand("EXIST,SOIL_PROFILE," + profile)
                                ) == 0
                            )
                                continue;

                            string records = (string)
                                gsa.GsaObj().GwaCommand("GET,SOIL_PROFILE.3," + profile);
                            if (string.IsNullOrWhiteSpace(records))
                                throw new InvalidDataException(
                                    "Could not read soil profile " + profile + "."
                                );

                            // GWA provides the layer numbers; Output_Extract uses zero-based positions.
                            foreach (
                                string record in records.Split(
                                    new[] { '\r', '\n' },
                                    StringSplitOptions.RemoveEmptyEntries
                                )
                            )
                            {
                                int layer = int.Parse(
                                    GsaComUtil.Arg(3, record),
                                    CultureInfo.InvariantCulture
                                );
                                string levelUnit,
                                    stressUnit,
                                    unusedUnit;
                                double level = ReadValue(
                                    gsa,
                                    profile,
                                    layer - 1,
                                    SoilLevelTop,
                                    out levelUnit
                                );
                                double eTop = ReadValue(
                                    gsa,
                                    profile,
                                    layer - 1,
                                    SoilETop,
                                    out stressUnit
                                );
                                double eBottom = ReadValue(
                                    gsa,
                                    profile,
                                    layer - 1,
                                    SoilEBottom,
                                    out unusedUnit
                                );
                                double poisson = ReadValue(
                                    gsa,
                                    profile,
                                    layer - 1,
                                    SoilPoisson,
                                    out unusedUnit
                                );
                                Console.WriteLine(
                                    "Profile {0} ({1}), layer {2} ({3}): level={4} {5}, E top={6} {7}, E bottom={8} {7}, Poisson={9}",
                                    profile,
                                    GsaComUtil.Arg(2, record),
                                    layer,
                                    GsaComUtil.Arg(4, record),
                                    level,
                                    levelUnit,
                                    eTop,
                                    stressUnit,
                                    eBottom,
                                    poisson
                                );
                            }
                        }

                        Console.WriteLine("Soil zones (bounds use model length units):");
                        highest = Convert.ToInt32(gsa.GsaObj().GwaCommand("HIGHEST,SOIL_ZONE"));
                        for (int zone = 1; zone <= highest; zone++)
                        {
                            if (
                                Convert.ToInt32(gsa.GsaObj().GwaCommand("EXIST,SOIL_ZONE," + zone))
                                == 0
                            )
                                continue;

                            string record = (string)
                                gsa.GsaObj().GwaCommand("GET,SOIL_ZONE.1," + zone);
                            if (string.IsNullOrWhiteSpace(record))
                                throw new InvalidDataException(
                                    "Could not read soil zone " + zone + "."
                                );
                            Console.WriteLine(
                                "Zone {0} ({1}): X=[{2}, {3}], Y=[{4}, {5}], profile={6}",
                                zone,
                                GsaComUtil.Arg(2, record),
                                GsaComUtil.Arg(3, record),
                                GsaComUtil.Arg(4, record),
                                GsaComUtil.Arg(5, record),
                                GsaComUtil.Arg(6, record),
                                GsaComUtil.Arg(7, record)
                            );
                        }
                    }
                    finally
                    {
                        if (gsa.GsaObj().Close() != 0)
                            throw new InvalidOperationException(
                                "GSA could not close the temporary model."
                            );
                        gsa.ReleaseGsa();
                    }
                }
                finally
                {
                    File.Delete(filePath);
                }
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Soil extraction failed: " + ex.Message);
                return 1;
            }
        }

        private static double ReadValue(
            GsaComUtil gsa,
            int profile,
            int position,
            int dataRef,
            out string unit
        )
        {
            // Report infinity and NaN rather than silently replacing them with zero.
            if (gsa.GsaObj().Output_Init(0x40, "global", "", dataRef, 0) != 0)
                throw new InvalidOperationException(
                    "Output_Init failed for data reference " + dataRef + "."
                );
            unit = gsa.GsaObj().Output_UnitString();
            if (gsa.GsaObj().Output_DataExist(profile) == 0)
                throw new InvalidOperationException(
                    "Output data does not exist for soil profile " + profile + "."
                );

            double value = (double)gsa.GsaObj().Output_Extract(profile, position);
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new InvalidDataException(
                    "Non-finite output for soil profile " + profile + "."
                );
            return value;
        }
    }
}
