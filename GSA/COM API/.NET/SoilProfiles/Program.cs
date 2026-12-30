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
        private const int SoilNumInter = 6000103;
        private const int SoilETop = 6000104;
        private const int SoilEBottom = 6000105;
        private const int SoilPoisson = 6000106;
        private const int SoilNonlinearCurve = 6000107;
        private const int SoilPsicCurve = 6000108;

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
                                int intermediateLevels = ReadIntegerValue(
                                    gsa,
                                    profile,
                                    layer - 1,
                                    SoilNumInter
                                );
                                string nonlinearCurve = ReadReferenceValue(
                                    gsa,
                                    profile,
                                    layer - 1,
                                    SoilNonlinearCurve
                                );
                                string psicProperty = ReadReferenceValue(
                                    gsa,
                                    profile,
                                    layer - 1,
                                    SoilPsicCurve
                                );

                                int expectedIntermediateLevels = int.Parse(
                                    GsaComUtil.Arg(7, record),
                                    CultureInfo.InvariantCulture
                                );
                                string expectedNonlinearCurve = NormalizeReference(
                                    GsaComUtil.Arg(11, record)
                                );
                                string expectedPsicProperty = NormalizeReference(
                                    GsaComUtil.Arg(12, record)
                                );
                                if (intermediateLevels != expectedIntermediateLevels)
                                    throw new InvalidDataException(
                                        "SOIL_NUM_INTER did not match the GWA record for profile "
                                            + profile
                                            + ", layer "
                                            + layer
                                            + "."
                                    );
                                if (nonlinearCurve != expectedNonlinearCurve)
                                    throw new InvalidDataException(
                                        "SOIL_NONLINEAR_CURVE did not match the GWA record for profile "
                                            + profile
                                            + ", layer "
                                            + layer
                                            + "."
                                    );
                                if (psicProperty != expectedPsicProperty)
                                    throw new InvalidDataException(
                                        "SOIL_PSIC_CURVE did not match the GWA record for profile "
                                            + profile
                                            + ", layer "
                                            + layer
                                            + "."
                                    );

                                Console.WriteLine(
                                    "Profile {0} ({1}), layer {2} ({3}): level={4} {5}, E top={6} {7}, E bottom={8} {7}, Poisson={9}, intermediate levels={10}, nonlinear curve={11}, PSI property={12}",
                                    profile,
                                    GsaComUtil.Arg(2, record),
                                    layer,
                                    GsaComUtil.Arg(4, record),
                                    level,
                                    levelUnit,
                                    eTop,
                                    stressUnit,
                                    eBottom,
                                    poisson,
                                    intermediateLevels,
                                    nonlinearCurve,
                                    psicProperty
                                );

                                if (nonlinearCurve.Length > 0)
                                    PrintCurve(
                                        gsa,
                                        "SOIL_CURVE",
                                        int.Parse(nonlinearCurve, CultureInfo.InvariantCulture),
                                        "strain",
                                        "factor"
                                    );
                                if (psicProperty.Length > 0)
                                    PrintPsicProperty(
                                        gsa,
                                        int.Parse(psicProperty, CultureInfo.InvariantCulture)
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
            InitialiseOutput(gsa, profile, dataRef);
            unit = gsa.GsaObj().Output_UnitString();

            double value = (double)gsa.GsaObj().Output_Extract(profile, position);
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new InvalidDataException(
                    "Non-finite output for soil profile " + profile + "."
                );
            return value;
        }

        private static int ReadIntegerValue(GsaComUtil gsa, int profile, int position, int dataRef)
        {
            InitialiseOutput(gsa, profile, dataRef);
            object value = gsa.GsaObj().Output_Extract(profile, position);
            if (value == null)
                throw new InvalidDataException("Null output for soil profile " + profile + ".");
            return Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        private static string ReadReferenceValue(
            GsaComUtil gsa,
            int profile,
            int position,
            int dataRef
        )
        {
            InitialiseOutput(gsa, profile, dataRef);
            object value = gsa.GsaObj().Output_Extract(profile, position);
            if (value == null)
                throw new InvalidDataException("Null output for soil profile " + profile + ".");
            return NormalizeReference(Convert.ToString(value, CultureInfo.InvariantCulture));
        }

        private static void InitialiseOutput(GsaComUtil gsa, int profile, int dataRef)
        {
            // Report infinity and NaN rather than silently replacing them with zero.
            if (gsa.GsaObj().Output_Init(0x40, "global", "", dataRef, 0) != 0)
                throw new InvalidOperationException(
                    "Output_Init failed for data reference " + dataRef + "."
                );
            if (gsa.GsaObj().Output_DataExist(profile) == 0)
                throw new InvalidOperationException(
                    "Output data does not exist for soil profile " + profile + "."
                );
        }

        private static string NormalizeReference(string reference)
        {
            if (string.IsNullOrWhiteSpace(reference))
                return string.Empty;

            int referenceId = int.Parse(reference, CultureInfo.InvariantCulture);
            return referenceId > 0
                ? referenceId.ToString(CultureInfo.InvariantCulture)
                : string.Empty;
        }

        private static void PrintCurve(
            GsaComUtil gsa,
            string key,
            int curveId,
            string xLabel,
            string yLabel
        )
        {
            string record = ReadGwaRecord(gsa, key, curveId);
            string name = GsaComUtil.Arg(2, record);
            int pointCount = ParseGwaInt(3, record, key + " point count");
            Console.WriteLine("{0} {1} ({2}):", key, curveId, name);
            for (int point = 0; point < pointCount; point++)
            {
                string x = GsaComUtil.Arg(4 + point * 2, record);
                string y = GsaComUtil.Arg(5 + point * 2, record);
                if (string.IsNullOrWhiteSpace(x) || string.IsNullOrWhiteSpace(y))
                    throw new InvalidDataException(
                        "Incomplete point data in " + key + " " + curveId + "."
                    );
                Console.WriteLine("  {0}={1}, {2}={3}", xLabel, x, yLabel, y);
            }
        }

        private static void PrintPsicProperty(GsaComUtil gsa, int propertyId)
        {
            string record = ReadGwaRecord(gsa, "SOIL_PSI_PROP", propertyId);
            Console.WriteLine(
                "PSI property {0} ({1}): X stress=[{2}, {3}], Y stress=[{4}, {5}], Z stress=[{6}, {7}], base stress=[{8}, {9}]",
                propertyId,
                GsaComUtil.Arg(2, record),
                GsaComUtil.Arg(7, record),
                GsaComUtil.Arg(8, record),
                GsaComUtil.Arg(9, record),
                GsaComUtil.Arg(10, record),
                GsaComUtil.Arg(11, record),
                GsaComUtil.Arg(12, record),
                GsaComUtil.Arg(13, record),
                GsaComUtil.Arg(14, record)
            );

            PrintReferencedPsicCurve(gsa, "X", GsaComUtil.Arg(3, record));
            PrintReferencedPsicCurve(gsa, "Y", GsaComUtil.Arg(4, record));
            PrintReferencedPsicCurve(gsa, "Z", GsaComUtil.Arg(5, record));
            PrintReferencedPsicCurve(gsa, "Base", GsaComUtil.Arg(6, record));
        }

        private static void PrintReferencedPsicCurve(
            GsaComUtil gsa,
            string direction,
            string reference
        )
        {
            string curveId = NormalizeReference(reference);
            if (curveId.Length == 0)
                return;

            Console.WriteLine("{0} interaction:", direction);
            PrintCurve(
                gsa,
                "SOIL_PSI_CURVE",
                int.Parse(curveId, CultureInfo.InvariantCulture),
                "relative displacement",
                "factor"
            );
        }

        private static string ReadGwaRecord(GsaComUtil gsa, string key, int recordId)
        {
            if (Convert.ToInt32(gsa.GsaObj().GwaCommand("EXIST," + key + "," + recordId)) == 0)
                throw new InvalidDataException(key + " record " + recordId + " does not exist.");

            object result = gsa.GsaObj().GwaCommand("GET," + key + ".1," + recordId);
            string records = result as string;
            if (string.IsNullOrWhiteSpace(records))
                throw new InvalidDataException(
                    "Could not read " + key + " record " + recordId + "."
                );

            string[] lines = records.Split(
                new[] { '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries
            );
            if (lines.Length != 1)
                throw new InvalidDataException(
                    "Expected one GWA record for " + key + " " + recordId + "."
                );
            return lines[0];
        }

        private static int ParseGwaInt(int position, string record, string description)
        {
            int value;
            if (
                !int.TryParse(
                    GsaComUtil.Arg(position, record),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out value
                )
                || value < 0
            )
                throw new InvalidDataException("Invalid " + description + " in GWA record.");
            return value;
        }
    }
}
