CREATE TABLE Dishes (
  Id INT IDENTITY PRIMARY KEY, Slug NVARCHAR(80) NOT NULL UNIQUE, Name NVARCHAR(120) NOT NULL, Category NVARCHAR(60) NOT NULL,
  Price DECIMAL(10,2) NOT NULL, Minutes INT NOT NULL, Info NVARCHAR(500) NOT NULL,
  Ingredients NVARCHAR(MAX) NOT NULL, Steps NVARCHAR(MAX) NOT NULL, ImageUrl NVARCHAR(400) NULL);
INSERT INTO Dishes (Slug,Name,Category,Price,Minutes,Info,Ingredients,Steps,ImageUrl) VALUES
 (N'mercimek-corbasi',N'Mercimek çorbası',N'Başlangıç',120,40,N'Tereyağlı pul biber ve limonla gelen klasik.',
 N'Kırmızı mercimek' + NCHAR(10) + N'Soğan' + NCHAR(10) + N'Havuç' + NCHAR(10) + N'Tereyağı' + NCHAR(10) + N'Pul biber' + NCHAR(10) + N'Limon',
 N'Soğan ve havuç tereyağında kavrulur.' + NCHAR(10) + N'Mercimek eklenip kaynatılır.' + NCHAR(10) + N'Süzülür, üzerine biberli yağ gezdirilir.',
 N'/images/mercimek-corbasi.jpg');
INSERT INTO Dishes (Slug,Name,Category,Price,Minutes,Info,Ingredients,Steps,ImageUrl) VALUES
 (N'enginar',N'Zeytinyağlı enginar',N'Başlangıç',210,50,N'Bahar sebzeleriyle soğuk servis.',
 N'Enginar' + NCHAR(10) + N'Bezelye' + NCHAR(10) + N'Havuç' + NCHAR(10) + N'Zeytinyağı' + NCHAR(10) + N'Dereotu',
 N'Enginarlar limonlu suda bekletilir.' + NCHAR(10) + N'Sebzelerle kısık ateşte pişirilir.' + NCHAR(10) + N'Soğuk servis edilir.',
 N'/images/enginar.jpg');
INSERT INTO Dishes (Slug,Name,Category,Price,Minutes,Info,Ingredients,Steps,ImageUrl) VALUES
 (N'adana-kebap',N'Adana kebap',N'Ana yemek',420,30,N'Zırh kıymasından, meşe kömüründe.',
 N'Kuzu kıyma' + NCHAR(10) + N'Kuyruk yağı' + NCHAR(10) + N'Kapya biber' + NCHAR(10) + N'Tuz',
 N'Et ve biber zırhla kıyılır.' + NCHAR(10) + N'Şişe elle sıvanır.' + NCHAR(10) + N'Kömürde pişirilir.',
 N'/images/adana-kebap.jpg');
INSERT INTO Dishes (Slug,Name,Category,Price,Minutes,Info,Ingredients,Steps,ImageUrl) VALUES
 (N'hunkar-begendi',N'Hünkâr beğendi',N'Ana yemek',460,120,N'Közlenmiş patlıcan yatağında kuzu.',
 N'Kuzu kuşbaşı' + NCHAR(10) + N'Patlıcan' + NCHAR(10) + N'Süt' + NCHAR(10) + N'Un' + NCHAR(10) + N'Kaşar',
 N'Kuzu ağır ateşte pişirilir.' + NCHAR(10) + N'Patlıcan közlenir.' + NCHAR(10) + N'Beğendi hazırlanıp et üzerine alınır.',
 N'/images/hunkar-begendi.jpg');
INSERT INTO Dishes (Slug,Name,Category,Price,Minutes,Info,Ingredients,Steps,ImageUrl) VALUES
 (N'manti',N'Mantı',N'Ana yemek',290,90,N'El açması hamur, sarımsaklı yoğurt.',
 N'Un' + NCHAR(10) + N'Yumurta' + NCHAR(10) + N'Dana kıyma' + NCHAR(10) + N'Yoğurt' + NCHAR(10) + N'Sarımsak',
 N'Hamur açılıp kare kesilir.' + NCHAR(10) + N'Harç konup haşlanır.' + NCHAR(10) + N'Yoğurt ve naneli yağla servis edilir.',
 N'/images/manti.jpg');
INSERT INTO Dishes (Slug,Name,Category,Price,Minutes,Info,Ingredients,Steps,ImageUrl) VALUES
 (N'sutlac',N'Fırın sütlaç',N'Tatlı',160,60,N'Taş fırında üstü kızarmış.',
 N'Süt' + NCHAR(10) + N'Pirinç' + NCHAR(10) + N'Şeker' + NCHAR(10) + N'Nişasta',
 N'Pirinç haşlanır.' + NCHAR(10) + N'Süt ve şekerle koyulaştırılır.' + NCHAR(10) + N'Güveçte fırınlanır.',
 N'/images/sutlac.jpg');
