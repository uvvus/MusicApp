using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using Plugin.Maui.Audio;

namespace OdtwarzaczMuzyki;

public partial class MainPage : ContentPage
{
    private readonly IAudioManager _audioManager;
    private IAudioPlayer _player;

    private List<SongModel> _songs = new();
    private int _currentIndex = -1;

    public MainPage()
    {
        InitializeComponent();
        _audioManager = AudioManager.Current;

        LoadSongsAsync();

        Dispatcher.StartTimer(TimeSpan.FromMilliseconds(500), () =>
        {
            if (_player != null && _player.IsPlaying)
            {
                ProgressSlider.Value = _player.CurrentPosition;
            }
            return true;
        });
    }

    private static FilePickerFileType GetAudioFileTypes()
    {
        return new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
        {
            { DevicePlatform.Android, new[] { "audio/*" } },
            { DevicePlatform.WinUI, new[] { ".mp3", ".wav", ".flac", ".aac", ".m4a", ".ogg" } },
            { DevicePlatform.iOS, new[] { "public.audio" } },
            { DevicePlatform.MacCatalyst, new[] { "public.audio" } }
        });
    }

    private async void Add_Button_Clicked(object sender, EventArgs e)
    {
        try
        {
            var pickOptions = new PickOptions
            {
                PickerTitle = "Wybierz pliki muzyczne",
                FileTypes = GetAudioFileTypes()
            };

            var results = await FilePicker.PickMultipleAsync(pickOptions);

            if (results != null)
            {
                foreach (var file in results)
                {
                    string savedPath;

                    if (!string.IsNullOrEmpty(file.FullPath))
                    {
                        savedPath = file.FullPath;
                    }
                    else
                    {
                        var localFile = Path.Combine(FileSystem.AppDataDirectory, file.FileName);
                        using var stream = await file.OpenReadAsync();
                        using var fs = File.Create(localFile);
                        await stream.CopyToAsync(fs);
                        savedPath = localFile;
                    }

                    _songs.Add(new SongModel
                    {
                        Title = Path.GetFileNameWithoutExtension(file.FileName),
                        Artist = "Unknown",
                        Path = savedPath
                    });
                }

                await SaveSongsAsync();
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Błąd", ex.Message, "OK");
        }
    }

    private async Task SaveSongsAsync()
    {
        var json = System.Text.Json.JsonSerializer.Serialize(_songs);
        File.WriteAllText(Path.Combine(FileSystem.AppDataDirectory, "songs.json"), json);
    }

    private void LoadSongsAsync()
    {
        string file = Path.Combine(FileSystem.AppDataDirectory, "songs.json");
        if (File.Exists(file))
        {
            var json = File.ReadAllText(file);
            var loaded = System.Text.Json.JsonSerializer.Deserialize<List<SongModel>>(json);
            if (loaded != null)
                _songs = loaded;
        }
    }

    private async Task PlaySongAsync(int index)
    {
        if (index < 0 || index >= _songs.Count)
            return;

        _currentIndex = index;
        var song = _songs[index];

        if (_player != null)
        {
            _player.Stop();
            _player.Dispose();
        }

        var audioStream = File.OpenRead(song.Path);
        _player = _audioManager.CreatePlayer(audioStream);

        SongTitleLabel.Text = song.Title;
        SongArtistLabel.Text = song.Artist;
        ProgressSlider.Maximum = _player.Duration;

        _player.Play();
    }

    private async void PlayButton_Clicked(object sender, EventArgs e)
    {
        if (_currentIndex == -1 && _songs.Count > 0)
            await PlaySongAsync(0);
        else
            _player?.Play();
    }

    private void PauseButton_Clicked(object sender, EventArgs e)
    {
        _player?.Pause();
    }

    private async void NextButton_Clicked(object sender, EventArgs e)
    {
        if (_songs.Count == 0) return;

        int next = (_currentIndex + 1) % _songs.Count;
        await PlaySongAsync(next);
    }

    private async void PrevButton_Clicked(object sender, EventArgs e)
    {
        if (_songs.Count == 0) return;

        int prev = (_currentIndex - 1 + _songs.Count) % _songs.Count;
        await PlaySongAsync(prev);
    }

    private void ProgressSlider_ValueChanged(object sender, ValueChangedEventArgs e)
    {
        if (_player != null && Math.Abs(_player.CurrentPosition - e.NewValue) > 1)
        {
            _player.Seek(e.NewValue);
        }
    }
}
public class SongModel
{
    public string Title { get; set; }
    public string Artist { get; set; }
    public string Path { get; set; }
}
