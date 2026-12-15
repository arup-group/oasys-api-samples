# GSA command line interface sample

The supplied `SampleCmdFile.gwc` opens `C:\Views.gwb`, so first copy the
included `Views.gwb` to that location or edit the path in the command file.
Use a copy: the sample deletes results and saves the model. It also writes
`C:\Views.csv` and `C:\Views.gwa` and requests printing and view exports.

Run the GWC file with GSA, using full paths if the files are not in the current
directory, for example:

```powershell
& "C:\Program Files\Oasys\GSA 10.3\GSA.exe" "C:\path\to\SampleCmdFile.gwc"
```

GSA writes a log beside the GWC file. The sample has not yet been verified to
complete with GSA 10.3.
