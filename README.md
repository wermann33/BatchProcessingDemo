# Batch Processing Demo (C#)

A small demo application that shows how to:

- read XML files from a folder,
- parse and validate them,
- move valid files to an `archive` folder,
- move invalid files to an `error` folder,
- and run the processor in different modes (run-once, loop, quartz).

This project is only for demonstration purposes.

---

## Usage

Run the application with one of the following modes:

### 1. Run once
Processes all files one time.

```
dotnet run -- run-once
```

### 2. Loop mode
Checks the input folder every 30 seconds.

```
dotnet run -- loop
```

### 3. Quartz (scheduled)
Runs based on a cron expression (demo uses every 10 seconds).

```
dotnet run -- quartz
```

### 4. Generate sample XML files
Creates valid and invalid demo files in the input folder.

```
dotnet run -- gen
```

If no mode is given, the default is **run-once**.

---

## XML Format

Expected structure:

```xml
<accessLogBatch batchDate="2025-11-06">
  <entry documentId="GUID" accessCount="5" />
</accessLogBatch>
```

Invalid files are automatically moved to the error folder.

---

## Folders

The application automatically creates these relative to the executable:

```
input/      # XML files to process
archive/    # valid and processed files
error/      # invalid files
```

---

## Cron Expression (Quartz)

The demo uses:

```
0/10 * * * * ?
```

→ triggers every 10 seconds.

For daily scheduling (01:00 AM), you would use:

```
0 0 1 * * ?
```

