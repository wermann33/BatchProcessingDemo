using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace BatchDemo;

// Simple batch processor that:
// - reads XML files from an input folder
// - prints the parsed data to the console
// - moves processed files to an archive or error folder
internal class AccessLogBatchProcessor
{
    private readonly string _inputFolder;
    private readonly string _archiveFolder;
    private readonly string _errorFolder;
    private readonly string _filePattern;

    // Represents one access entry from the XML file.
    private record AccessEntry(Guid DocumentId, int AccessCount);

    public AccessLogBatchProcessor(
        string inputFolder,
        string archiveFolder,
        string errorFolder,
        string filePattern)
    {
        _inputFolder = inputFolder;
        _archiveFolder = archiveFolder;
        _errorFolder = errorFolder;
        _filePattern = filePattern;
    }

    // Runs exactly one processing pass:
    // - ensure folders exist
    // - find all matching XML files
    // - process each file once
    public System.Threading.Tasks.Task RunOnceAsync()
    {
        // Ensure folders exist (idempotent operation)
        Directory.CreateDirectory(_inputFolder);
        Directory.CreateDirectory(_archiveFolder);
        Directory.CreateDirectory(_errorFolder);

        // Find all files matching the pattern, e.g. "access-*.xml"
        var files = Directory.GetFiles(_inputFolder, _filePattern);

        if (files.Length == 0)
        {
            Console.WriteLine("No files to process.");
            return System.Threading.Tasks.Task.CompletedTask;
        }

        Console.WriteLine($"Found {files.Length} file(s) to process.");

        foreach (var path in files.OrderBy(p => p))
        {
            ProcessSingleFile(path);
        }

        return System.Threading.Tasks.Task.CompletedTask;
    }

    // Processes one XML file:
    // - parse XML
    // - print entries
    // - move file to archive or error folder
    private void ProcessSingleFile(string path)
    {
        var fileName = Path.GetFileName(path);
        Console.WriteLine($"--- Processing file: {fileName} ---");

        try
        {
            // Read and parse the XML into a date + entries list
            var (batchDate, entries) = ReadXml(path);

            Console.WriteLine($"Batch date: {batchDate}");
            Console.WriteLine($"Entries   : {entries.Count}");

            // "Business logic": here we only print to console.
            // In a real project, this is where you would write to a database.
            foreach (var e in entries)
            {
                Console.WriteLine($"  Document {e.DocumentId} => AccessCount = {e.AccessCount}");
            }

            // If everything worked, move file to archive
            MoveSafe(path, Path.Combine(_archiveFolder, fileName));
            Console.WriteLine($"File archived to: {_archiveFolder}");
        }
        catch (Exception ex)
        {
            // Any exception means we cannot trust this file,
            // so we move it to the error folder for manual inspection.
            Console.WriteLine($"ERROR processing file {fileName}: {ex.Message}");
            MoveSafe(path, Path.Combine(_errorFolder, fileName));
            Console.WriteLine($"File moved to error folder: {_errorFolder}");
        }
    }

    // Reads a single XML file and extracts:
    // - the batch date
    // - a list of (DocumentId, AccessCount) entries
    //
    // Expected format:
    //
    // <accessLogBatch batchDate="2025-11-06">
    //   <entry documentId="GUID" accessCount="5" />
    //   <entry documentId="GUID" accessCount="3" />
    // </accessLogBatch>
    //
    private static (DateOnly batchDate, List<AccessEntry> entries) ReadXml(string path)
    {
        var xdoc = XDocument.Load(path);
        var root = xdoc.Root ?? throw new InvalidDataException("Missing root element.");

        var batchDateAttr = root.Attribute("batchDate")?.Value
            ?? throw new InvalidDataException("Missing attribute 'batchDate'.");

        var batchDate = DateOnly.Parse(batchDateAttr);

        var entries = root.Elements("entry")
            .Select(e =>
            {
                var docIdStr = e.Attribute("documentId")?.Value
                    ?? throw new InvalidDataException("Missing 'documentId' attribute.");
                var accessCountStr = e.Attribute("accessCount")?.Value
                    ?? throw new InvalidDataException("Missing 'accessCount' attribute.");

                if (!Guid.TryParse(docIdStr, out var docId))
                    throw new InvalidDataException($"Invalid GUID: {docIdStr}");

                if (!int.TryParse(accessCountStr, out var count))
                    throw new InvalidDataException($"Invalid accessCount: {accessCountStr}");

                if (count < 0)
                    throw new InvalidDataException("accessCount must be >= 0.");

                return new AccessEntry(docId, count);
            })
            .ToList();

        return (batchDate, entries);
    }

    // Helper function to move a file and overwrite the destination if necessary.
    private static void MoveSafe(string src, string dst)
    {
        var dstDir = Path.GetDirectoryName(dst);
        if (!string.IsNullOrEmpty(dstDir))
        {
            Directory.CreateDirectory(dstDir);
        }

        if (File.Exists(dst)) File.Delete(dst);
        File.Move(src, dst);
    }
}
