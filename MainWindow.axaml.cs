using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media.Imaging;
using LibVLCSharp.Shared;
using LibVLCSharp.Avalonia;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace capture_img;

public partial class MainWindow : Window
{
    private LibVLC? _libVLC;
    private MediaPlayer? _mediaPlayer;
    private string _gateEntry;
    private string _rtspUrl;
    private List<CapturedImage> _capturedImages = new();
    private const string ApiUrl = "https://your-cpi-api-endpoint.com/upload"; // Replace with actual CPI API URL

    public MainWindow(string gateEntry, string rtspUrl)
    {
        _gateEntry = gateEntry;
        _rtspUrl = rtspUrl;
        InitializeComponent();
        SetupVLC();
    }


    private void SetupVLC()
    {
        Core.Initialize();
        _libVLC = new LibVLC();
        _mediaPlayer = new MediaPlayer(_libVLC);

        var videoView = this.FindControl<VideoView>("VideoView");
        if (videoView != null)
        {
            videoView.MediaPlayer = _mediaPlayer;
            var media = new Media(_libVLC, _rtspUrl, FromType.FromLocation);
            _mediaPlayer.Media = media;
            _mediaPlayer.Play();
        }
    }

    private async void OnCaptureClicked(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_mediaPlayer != null)
        {
            string tempPath = Path.GetTempFileName() + ".png";
            bool success = _mediaPlayer.TakeSnapshot(0, tempPath, 0, 0);
            if (success)
            {
                byte[] imageBytes = File.ReadAllBytes(tempPath);
                string base64Image = Convert.ToBase64String(imageBytes);
                
                var capturedImage = new CapturedImage
                {
                    ImagePath = tempPath,
                    Base64Data = base64Image,
                    CaptureTime = DateTime.Now
                };
                
                _capturedImages.Add(capturedImage);
                DisplayCapturedImage(capturedImage);
                UpdateButtonStates();
                UpdateStatus($"Image captured at {capturedImage.CaptureTime:yyyy-MM-dd HH:mm:ss}");
            }
        }
    }

    private void DisplayCapturedImage(CapturedImage capturedImage)
    {
        var imagesPanel = this.FindControl<StackPanel>("ImagesPanel");
        if (imagesPanel != null)
        {
            var border = new Border
            {
                BorderThickness = new Avalonia.Thickness(1),
                BorderBrush = Avalonia.Media.Brushes.Gray,
                CornerRadius = new Avalonia.CornerRadius(4),
                Padding = new Avalonia.Thickness(5),
                Margin = new Avalonia.Thickness(0, 0, 0, 5)
            };

            try
            {
                var bitmap = new Bitmap(capturedImage.ImagePath);
                var image = new Image
                {
                    Source = bitmap,
                    Height = 150,
                    Stretch = Avalonia.Media.Stretch.UniformToFill
                };

                var stackPanel = new StackPanel { Spacing = 5 };
                stackPanel.Children.Add(image);
                
                var timeText = new TextBlock
                {
                    Text = $"Captured: {capturedImage.CaptureTime:HH:mm:ss}",
                    FontSize = 12
                };
                stackPanel.Children.Add(timeText);

                border.Child = stackPanel;
                imagesPanel.Children.Add(border);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error displaying image: {ex.Message}");
            }
        }
    }

    private void OnRetakeClicked(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _capturedImages.Clear();
        var imagesPanel = this.FindControl<StackPanel>("ImagesPanel");
        if (imagesPanel != null)
        {
            imagesPanel.Children.Clear();
        }
        UpdateButtonStates();
        UpdateStatus("Images cleared. Ready to capture new images.");
    }

    private async void OnApproveClicked(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_capturedImages.Count == 0)
        {
            UpdateStatus("No images to send. Please capture images first.", isError: true);
            return;
        }

        UpdateStatus("Sending images to SAP CPI...");
        
        try
        {
            bool allSuccess = true;
            for (int i = 0; i < _capturedImages.Count; i++)
            {
                bool success = await SendToApi(_gateEntry, _capturedImages[i].Base64Data, i + 1);
                if (!success)
                {
                    allSuccess = false;
                }
            }

            if (allSuccess)
            {
                UpdateStatus($"Successfully sent {_capturedImages.Count} image(s) to SAP!");
                // Clear images after successful send
                _capturedImages.Clear();
                var imagesPanel = this.FindControl<StackPanel>("ImagesPanel");
                if (imagesPanel != null)
                {
                    imagesPanel.Children.Clear();
                }
                UpdateButtonStates();
            }
            else
            {
                UpdateStatus("Some images failed to send. Please try again.", isError: true);
            }
        }
        catch (Exception ex)
        {
            UpdateStatus($"Error sending images: {ex.Message}", isError: true);
        }
    }

    private async Task<bool> SendToApi(string gateEntry, string base64Image, int imageNumber)
    {
        try
        {
            using var client = new HttpClient();
            // Adjust the JSON payload according to your SAP CPI API requirements
            var payload = new
            {
                gateEntry = gateEntry,
                image = base64Image,
                imageNumber = imageNumber,
                timestamp = DateTime.UtcNow
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await client.PostAsync(ApiUrl, content);
            
            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine($"Image {imageNumber} sent successfully");
                return true;
            }
            else
            {
                Console.WriteLine($"Failed to send image {imageNumber}: {response.StatusCode}");
                return false;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error sending image {imageNumber}: {ex.Message}");
            return false;
        }
    }

    private void UpdateButtonStates()
    {
        var retakeButton = this.FindControl<Button>("RetakeButton");
        var approveButton = this.FindControl<Button>("ApproveButton");
        
        bool hasImages = _capturedImages.Count > 0;
        
        if (retakeButton != null)
            retakeButton.IsEnabled = hasImages;
        if (approveButton != null)
            approveButton.IsEnabled = hasImages;
    }

    private void UpdateStatus(string message, bool isError = false)
    {
        var statusMessage = this.FindControl<TextBlock>("StatusMessage");
        if (statusMessage != null)
        {
            statusMessage.Text = message;
            if (isError)
                statusMessage.Foreground = Avalonia.Media.Brushes.Red;
            else
                statusMessage.Foreground = Avalonia.Media.Brushes.DarkGreen;
        }
    }

    private class CapturedImage
    {
        public string ImagePath { get; set; } = "";
        public string Base64Data { get; set; } = "";
        public DateTime CaptureTime { get; set; }
    }
}