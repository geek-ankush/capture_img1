# Capture Image from RTSP Stream

A C# Avalonia application that displays a live RTSP video stream and allows capturing images, then sends them in base64 format along with a gate entry number to a CPI API.

## Prerequisites

- .NET 9.0
- LibVLC (install on Linux: `sudo apt install libvlc-dev`)

## Usage

Run the application with command line arguments:

```
dotnet run <gate_entry_number> <rtsp_url>
```

Example:

```
dotnet run "GATE001" "rtsp://192.168.1.100:554/stream"
```

## Features

- Live video stream from RTSP URL
- Capture image button
- Automatic upload of captured image in base64 to CPI API

## Configuration

Update the `ApiUrl` constant in `MainWindow.axaml.cs` with your actual CPI API endpoint.

## SAP CPI Integration

To consume the captured images in SAP via CPI:

1. **Create an Integration Flow in SAP CPI:**
   - Log in to SAP Cloud Platform Integration.
   - Create a new integration flow.

2. **Set up HTTP Receiver:**
   - Add an HTTP adapter as the sender.
   - Configure the endpoint URL (this will be your `ApiUrl`).

3. **Process the Request:**
   - Use a JSON-to-XML converter to parse the incoming JSON payload.
   - Extract `gateEntry` and `image` fields.

4. **Decode and Store the Image:**
   - Use a Base64 decoder to convert the `image` string back to binary.
   - Store the image in SAP (e.g., via OData or file storage) or send to SAP S/4HANA.

5. **Handle Gate Entry:**
   - Use the `gateEntry` value to update relevant SAP records or trigger workflows.

Example CPI Flow:
- Start Event (HTTP) → JSON-to-XML → Base64 Decoder → Content Modifier → End Event (OData/SOAP to SAP)

Ensure the CPI endpoint is secured and accessible from the application environment.

## Calling from ABAP

To launch the application from SAP ABAP, passing the gate entry number and RTSP URL as parameters:

1. **Build the Executable:**
   - Publish the application for the target platform (e.g., Windows for SAP GUI).
   - Use `dotnet publish -c Release -r win-x64 --self-contained` to create a standalone executable.

2. **ABAP Code Example:**
   - Use `CL_GUI_FRONTEND_SERVICES=>EXECUTE` to run the executable on the client machine.

   ```abap
   DATA: lv_gate_entry TYPE string,
         lv_rtsp_url TYPE string,
         lv_command TYPE string.

   " Get gate entry and RTSP URL from SAP data
   lv_gate_entry = 'GATE001'.
   lv_rtsp_url = 'rtsp://192.168.1.100:554/stream'.

   " Build command with arguments
   CONCATENATE 'path\to\capture_img.exe' lv_gate_entry lv_rtsp_url INTO lv_command SEPARATED BY space.

   " Execute the command
   CALL METHOD CL_GUI_FRONTEND_SERVICES=>EXECUTE
     EXPORTING
       APPLICATION = lv_command
       SYNCHRONOUS = 'X'  " Wait for completion
     EXCEPTIONS
       OTHERS = 1.
   ```

3. **Notes:**
   - Ensure the executable path is accessible to the SAP GUI client.
   - Handle errors and user permissions appropriately.
   - The application will run on the user's machine and send data to the CPI API.