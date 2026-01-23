using FrightVision.Data;
using FrightVision.Data.Model;

namespace Frightvision.InitialiseApp
{
    internal static class Database
    {
        public static void Init()
        {
            using (DatabaseContext db = new())
            {
                var outlay = db.Outlays.FirstOrDefault(o => o.Description == OutlayEntity.ProductionOutlayKey);

                if (outlay is not null)
                {
                    Console.WriteLine($"The production Outlay record already exists, manually backup or reset the database before continuing");

                    return;
                }

                SceneEntity[] scenes = new SceneEntity[5];

                for (int i = 0; i < 5; i++)
                {
                    scenes[i] = new SceneEntity();
                    scenes[i].CameraConfig = new CameraConfigurationEntity();
                    scenes[i].ReaderConfig = new ReaderConfigurationEntity();

                    scenes[i].Name = "scene_" + (i + 1);
                    scenes[i].Description = $"Default Scene {i + 1}";
                }

                outlay = new OutlayEntity
                {
                    Name = "Frightvision Production Outlay",
                    Description = OutlayEntity.ProductionOutlayKey,
                    Created = DateTime.Now,
                    Scenes = scenes,
                };

                Console.WriteLine($"Adding Outlay dated {outlay.Created}");
                db.Outlays.Add(outlay);
                db.SaveChanges();
            }

            Console.WriteLine("Done!");
        }
    }
}
