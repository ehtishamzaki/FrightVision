BEGIN TRANSACTION;
INSERT INTO "CameraConfiguration" ("Id","CameraType","IpAddress","RstpPort","MonitoringPort","Channel","Username","Password") VALUES (1,2,'192.168.1.108',554,37777,0,'fv_net_user','Videobooth99!');
INSERT INTO "Outlays" ("Id","Name","Description","Created") VALUES (1,'My First Outlay','One camera, one reader, no holds barred','2022-08-22T14:53:00.000');
INSERT INTO "ReaderConfiguration" ("Id","CommsLinkType","EthPort","IpAddress","ReaderType") VALUES (1,2,200,'192.168.0.200',3);
INSERT INTO "Scene" ("Id","OutlayId","ReaderConfigId","CameraConfigId","Name","Description") VALUES (1,1,1,1,'Test Scene 1','Dahua Camera, Sysiot reader, integration testing');
COMMIT;
