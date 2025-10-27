using System;
using System.IO;
using System.Threading;
using NAudio.Wave;
using Vosk;

namespace VoskSpeechToText
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Vosk Speech-to-Text Uygulaması");
            Console.WriteLine("==============================");

            // Model yolunu belirleyin (proje bin klasöründeki model klasörünün yolu)
            string modelPath = "vosk-model-small-tr-0.3"; // Türkçe model

            // Eğer model bulunamazsa uyarı ver
            if (!Directory.Exists(modelPath))
            {
                Console.WriteLine($"HATA: Model bulunamadı: {modelPath}");
                Console.WriteLine("Lütfen modeli doğru konuma yerleştirdiğinizden emin olun.");
                return;
            }

            try
            {
                // Vosk modelini yükle
                Console.WriteLine("Model yükleniyor...");
                Model model = new Model(modelPath);
                Console.WriteLine("Model başarıyla yüklendi!");

                // Ses tanıma nesnesini oluştur
                VoskRecognizer recognizer = new VoskRecognizer(model, 16000.0f);
                recognizer.SetMaxAlternatives(0);
                recognizer.SetWords(true);

                // Ses kaydı için ayarlar
                int sampleRate = 16000;
                int bufferMs = 100;

                // Mikrofon girişini başlat
                Console.WriteLine("\nMikrofondan ses dinleniyor...");
                Console.WriteLine("Konuşmaya başlayın (Çıkmak için ESC tuşuna basın)");

                using (WaveInEvent waveIn = new WaveInEvent())
                {
                    waveIn.WaveFormat = new WaveFormat(sampleRate, 1);
                    waveIn.BufferMilliseconds = bufferMs;
                    waveIn.DeviceNumber = 0; // Varsayılan mikrofon

                    // Ses verisi geldiğinde tetiklenecek event
                    waveIn.DataAvailable += (sender, e) =>
                    {
                        // Ses verisini Vosk'a gönder
                        if (recognizer.AcceptWaveform(e.Buffer, e.BytesRecorded))
                        {
                            // Tam sonuç alındı
                            string result = recognizer.Result();
                            Console.WriteLine($"Tanınan: {ParseResult(result)}");
                        }
                        else
                        {
                            // Kısmi sonuç
                            string partialResult = recognizer.PartialResult();
                            var partial = ParsePartialResult(partialResult);
                            if (!string.IsNullOrEmpty(partial))
                            {
                                Console.Write($"\rKısmi: {partial}          ");
                            }
                        }
                    };

                    // Kaydı başlat
                    waveIn.StartRecording();

                    // ESC tuşuna basılana kadar bekle
                    Console.WriteLine("Kayıt başladı. Konuşun... (Çıkmak için ESC'ye basın)");
                    while (Console.ReadKey(true).Key != ConsoleKey.Escape)
                    {
                        // ESC tuşuna basılana kadar döngüde kal
                    }

                    // Kaydı durdur
                    waveIn.StopRecording();
                    Console.WriteLine("\nKayıt durduruldu.");

                    // Son sonuçları al
                    string finalResult = recognizer.FinalResult();
                    Console.WriteLine($"Son sonuç: {ParseResult(finalResult)}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Hata oluştu: {ex.Message}");
            }

            Console.WriteLine("\nÇıkmak için herhangi bir tuşa basın...");
            Console.ReadKey();
        }

        // JSON sonucundan metni çıkar
        static string ParseResult(string jsonResult)
        {
            try
            {
                dynamic result = Newtonsoft.Json.JsonConvert.DeserializeObject(jsonResult);
                return result.text ?? "";
            }
            catch
            {
                return "";
            }
        }

        // Kısmi sonuçtan metni çıkar
        static string ParsePartialResult(string jsonResult)
        {
            try
            {
                dynamic result = Newtonsoft.Json.JsonConvert.DeserializeObject(jsonResult);
                return result.partial ?? "";
            }
            catch
            {
                return "";
            }
        }
    }
}