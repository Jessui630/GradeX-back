-- GradeX - poblado idempotente del catalogo de marcas por categoria.
--
-- NO ELIMINA NI MODIFICA DATOS EXISTENTES.
-- Inserta solo marcas y vinculos oficiales faltantes. No toca usuarios,
-- solicitudes, productos, evidencias, certificados ni migraciones.
-- Pensado para ejecutarse despues de las migraciones oficiales y de
-- docs/database/Reparar-Catalogo-Sprint1.sql.
--
-- Ejecutar en una base aislada primero y luego, con autorizacion, en Azure SQL:
--   sqlcmd -S <servidor> -d GradeX_DevCloud -G -I -f 65001 -i docs/database/Poblar-Catalogo-Marcas.sql
--
-- Idempotencia: una segunda ejecucion no inserta filas nuevas. La validacion
-- final exige al menos una marca activa por cada categoria oficial.

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @CategoriasOficiales TABLE
    (
        Nombre nvarchar(200) NOT NULL PRIMARY KEY,
        Descripcion nvarchar(600) NULL
    );
    INSERT INTO @CategoriasOficiales (Nombre, Descripcion) VALUES
        (N'Sneakers', N'Calzado deportivo y urbano'),
        (N'Ropa', N'Prendas y accesorios textiles'),
        (N'Coleccionables', N'Artículos de colección'),
        (N'TCG', N'Juegos de cartas coleccionables'),
        (N'Consolas', N'Consolas y videojuegos'),
        (N'Teléfonos', N'Teléfonos y dispositivos móviles'),
        (N'Laptops', N'Computadoras portátiles'),
        (N'Computadoras y componentes', N'Equipos y componentes de cómputo');

    -- Completa categorias oficiales ausentes en instalaciones nuevas. No
    -- reactiva categorias que un administrador haya desactivado.
    INSERT INTO dbo.Categoria (Nombre, Descripcion, Activa)
    SELECT o.Nombre, o.Descripcion, 1
    FROM @CategoriasOficiales o
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.Categoria c
        WHERE LTRIM(RTRIM(c.Nombre)) COLLATE Latin1_General_CI_AI =
              o.Nombre COLLATE Latin1_General_CI_AI
    );

    DECLARE @Marcas TABLE
    (
        Nombre nvarchar(200) NOT NULL PRIMARY KEY
    );
    INSERT INTO @Marcas (Nombre) VALUES
        (N'Acer'),
        (N'Adidas'),
        (N'Alcatel'),
        (N'Alienware'),
        (N'AMD'),
        (N'American Eagle'),
        (N'Analogue'),
        (N'Anbernic'),
        (N'Andrea'),
        (N'Apple'),
        (N'Arctic'),
        (N'ASICS'),
        (N'ASRock'),
        (N'ASUS'),
        (N'ASUS ROG'),
        (N'Atari'),
        (N'AYANEO'),
        (N'Bandai'),
        (N'Banpresto'),
        (N'be quiet!'),
        (N'BlackBerry'),
        (N'Blitzway'),
        (N'Broccoli'),
        (N'Brooks'),
        (N'Bushiroad'),
        (N'Calvin Klein'),
        (N'Carhartt'),
        (N'Chuwi'),
        (N'Cklass'),
        (N'Columbia'),
        (N'Compaq'),
        (N'Converse'),
        (N'Cooler Master'),
        (N'Corsair'),
        (N'Crucial'),
        (N'Cryptozoic Entertainment'),
        (N'Cuidado con el Perro'),
        (N'DeepCool'),
        (N'Dell'),
        (N'Diadora'),
        (N'Diamond Select Toys'),
        (N'Dickies'),
        (N'Diesel'),
        (N'Disney Lorcana'),
        (N'Distroller'),
        (N'Dynabook'),
        (N'Ensky'),
        (N'Evercade'),
        (N'EVGA'),
        (N'Fairphone'),
        (N'Fantasy Flight Games'),
        (N'Fila'),
        (N'Flexi'),
        (N'Force of Will'),
        (N'Fractal Design'),
        (N'Framework'),
        (N'Fujitsu'),
        (N'Funko'),
        (N'Furor'),
        (N'Gap'),
        (N'Gateway'),
        (N'Gigabyte'),
        (N'Good Smile Company'),
        (N'Google'),
        (N'GPD'),
        (N'Guess'),
        (N'H&M'),
        (N'Hasbro'),
        (N'Hoka'),
        (N'Honor'),
        (N'Hot Toys'),
        (N'HP'),
        (N'HTC'),
        (N'Huawei'),
        (N'Hugo Boss'),
        (N'Infinix'),
        (N'Intel'),
        (N'Iron Studios'),
        (N'itel'),
        (N'Jada Toys'),
        (N'Jordan'),
        (N'K-Swiss'),
        (N'Kingston'),
        (N'Konami'),
        (N'Kotobukiya'),
        (N'Lacoste'),
        (N'Lanix'),
        (N'Lee'),
        (N'Legend Story Studios'),
        (N'LEGO'),
        (N'Lenovo'),
        (N'Lenovo Legion'),
        (N'Levi''s'),
        (N'LG'),
        (N'Lian Li'),
        (N'Logitech'),
        (N'Logitech G'),
        (N'Mattel'),
        (N'McFarlane Toys'),
        (N'Medicom Toy'),
        (N'Meizu'),
        (N'MetaZoo Games'),
        (N'Mezco Toyz'),
        (N'Microsoft Surface'),
        (N'Microsoft Xbox'),
        (N'Mizuno'),
        (N'Moose Toys'),
        (N'Motorola'),
        (N'MSI'),
        (N'NEC'),
        (N'NECA'),
        (N'New Balance'),
        (N'Nike'),
        (N'Nintendo'),
        (N'Noctua'),
        (N'Nokia'),
        (N'Nothing'),
        (N'Nubia'),
        (N'NVIDIA'),
        (N'NZXT'),
        (N'On'),
        (N'OnePlus'),
        (N'OPPO'),
        (N'Panam'),
        (N'Panasonic'),
        (N'Panic'),
        (N'Panini'),
        (N'Patagonia'),
        (N'Playmates Toys'),
        (N'Polymega'),
        (N'Prime 1 Studio'),
        (N'Puma'),
        (N'Purism'),
        (N'Ralph Lauren'),
        (N'Ravensburger'),
        (N'Razer'),
        (N'realme'),
        (N'Reebok'),
        (N'Retroid'),
        (N'Salomon'),
        (N'Samsung'),
        (N'Saucony'),
        (N'Seagate'),
        (N'Seasonic'),
        (N'Sega'),
        (N'Sideshow Collectibles'),
        (N'SK hynix'),
        (N'Skechers'),
        (N'SNK'),
        (N'Sony'),
        (N'Sony PlayStation'),
        (N'Spin Master'),
        (N'SteelSeries'),
        (N'Super7'),
        (N'System76'),
        (N'TCL'),
        (N'Teclast'),
        (N'Tecno'),
        (N'The North Face'),
        (N'The Pokemon Company'),
        (N'Thermaltake'),
        (N'Tommy Hilfiger'),
        (N'Topps'),
        (N'Toshiba'),
        (N'Under Armour'),
        (N'Uniqlo'),
        (N'Upper Deck'),
        (N'VAIO'),
        (N'Valve'),
        (N'Vans'),
        (N'vivo'),
        (N'Western Digital'),
        (N'Wizards of the Coast'),
        (N'WizKids'),
        (N'Wrangler'),
        (N'Xiaomi'),
        (N'Zara'),
        (N'Zonda'),
        (N'ZTE'),
        (N'Zuru');

    -- Evita duplicados por mayusculas, minusculas o espacios perifericos.
    INSERT INTO dbo.Marca (Nombre, Activa)
    SELECT m.Nombre, 1
    FROM @Marcas m
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.Marca x
        WHERE LTRIM(RTRIM(x.Nombre)) COLLATE Latin1_General_CI_AI =
              m.Nombre COLLATE Latin1_General_CI_AI
    );

    DECLARE @CategoriaMarca TABLE
    (
        Categoria nvarchar(200) NOT NULL,
        Marca nvarchar(200) NOT NULL,
        PRIMARY KEY (Categoria, Marca)
    );
    INSERT INTO @CategoriaMarca (Categoria, Marca) VALUES
        (N'Sneakers', N'Adidas'),
        (N'Sneakers', N'Andrea'),
        (N'Sneakers', N'ASICS'),
        (N'Sneakers', N'Brooks'),
        (N'Sneakers', N'Cklass'),
        (N'Sneakers', N'Converse'),
        (N'Sneakers', N'Diadora'),
        (N'Sneakers', N'Fila'),
        (N'Sneakers', N'Flexi'),
        (N'Sneakers', N'Hoka'),
        (N'Sneakers', N'Jordan'),
        (N'Sneakers', N'K-Swiss'),
        (N'Sneakers', N'Lacoste'),
        (N'Sneakers', N'Mizuno'),
        (N'Sneakers', N'New Balance'),
        (N'Sneakers', N'Nike'),
        (N'Sneakers', N'On'),
        (N'Sneakers', N'Panam'),
        (N'Sneakers', N'Puma'),
        (N'Sneakers', N'Reebok'),
        (N'Sneakers', N'Salomon'),
        (N'Sneakers', N'Saucony'),
        (N'Sneakers', N'Skechers'),
        (N'Sneakers', N'Under Armour'),
        (N'Sneakers', N'Vans'),
        (N'Ropa', N'Adidas'),
        (N'Ropa', N'American Eagle'),
        (N'Ropa', N'Calvin Klein'),
        (N'Ropa', N'Carhartt'),
        (N'Ropa', N'Columbia'),
        (N'Ropa', N'Cuidado con el Perro'),
        (N'Ropa', N'Dickies'),
        (N'Ropa', N'Diesel'),
        (N'Ropa', N'Furor'),
        (N'Ropa', N'Gap'),
        (N'Ropa', N'Guess'),
        (N'Ropa', N'H&M'),
        (N'Ropa', N'Hugo Boss'),
        (N'Ropa', N'Lacoste'),
        (N'Ropa', N'Lee'),
        (N'Ropa', N'Levi''s'),
        (N'Ropa', N'Nike'),
        (N'Ropa', N'Patagonia'),
        (N'Ropa', N'Puma'),
        (N'Ropa', N'Ralph Lauren'),
        (N'Ropa', N'Reebok'),
        (N'Ropa', N'The North Face'),
        (N'Ropa', N'Tommy Hilfiger'),
        (N'Ropa', N'Under Armour'),
        (N'Ropa', N'Uniqlo'),
        (N'Ropa', N'Wrangler'),
        (N'Ropa', N'Zara'),
        (N'Coleccionables', N'Bandai'),
        (N'Coleccionables', N'Banpresto'),
        (N'Coleccionables', N'Blitzway'),
        (N'Coleccionables', N'Diamond Select Toys'),
        (N'Coleccionables', N'Distroller'),
        (N'Coleccionables', N'Funko'),
        (N'Coleccionables', N'Good Smile Company'),
        (N'Coleccionables', N'Hasbro'),
        (N'Coleccionables', N'Hot Toys'),
        (N'Coleccionables', N'Iron Studios'),
        (N'Coleccionables', N'Jada Toys'),
        (N'Coleccionables', N'Kotobukiya'),
        (N'Coleccionables', N'LEGO'),
        (N'Coleccionables', N'Mattel'),
        (N'Coleccionables', N'McFarlane Toys'),
        (N'Coleccionables', N'Medicom Toy'),
        (N'Coleccionables', N'Mezco Toyz'),
        (N'Coleccionables', N'Moose Toys'),
        (N'Coleccionables', N'NECA'),
        (N'Coleccionables', N'Playmates Toys'),
        (N'Coleccionables', N'Prime 1 Studio'),
        (N'Coleccionables', N'Sideshow Collectibles'),
        (N'Coleccionables', N'Spin Master'),
        (N'Coleccionables', N'Super7'),
        (N'Coleccionables', N'Zuru'),
        (N'TCG', N'Bandai'),
        (N'TCG', N'Broccoli'),
        (N'TCG', N'Bushiroad'),
        (N'TCG', N'Cryptozoic Entertainment'),
        (N'TCG', N'Disney Lorcana'),
        (N'TCG', N'Ensky'),
        (N'TCG', N'Fantasy Flight Games'),
        (N'TCG', N'Force of Will'),
        (N'TCG', N'Konami'),
        (N'TCG', N'Legend Story Studios'),
        (N'TCG', N'MetaZoo Games'),
        (N'TCG', N'Panini'),
        (N'TCG', N'Ravensburger'),
        (N'TCG', N'The Pokemon Company'),
        (N'TCG', N'Topps'),
        (N'TCG', N'Upper Deck'),
        (N'TCG', N'Wizards of the Coast'),
        (N'TCG', N'WizKids'),
        (N'Consolas', N'Analogue'),
        (N'Consolas', N'Anbernic'),
        (N'Consolas', N'ASUS ROG'),
        (N'Consolas', N'Atari'),
        (N'Consolas', N'AYANEO'),
        (N'Consolas', N'Evercade'),
        (N'Consolas', N'GPD'),
        (N'Consolas', N'Lenovo Legion'),
        (N'Consolas', N'Logitech G'),
        (N'Consolas', N'Microsoft Xbox'),
        (N'Consolas', N'MSI'),
        (N'Consolas', N'NEC'),
        (N'Consolas', N'Nintendo'),
        (N'Consolas', N'Panic'),
        (N'Consolas', N'Polymega'),
        (N'Consolas', N'Retroid'),
        (N'Consolas', N'Sega'),
        (N'Consolas', N'SNK'),
        (N'Consolas', N'Sony PlayStation'),
        (N'Consolas', N'Valve'),
        (N'Teléfonos', N'Alcatel'),
        (N'Teléfonos', N'Apple'),
        (N'Teléfonos', N'ASUS'),
        (N'Teléfonos', N'BlackBerry'),
        (N'Teléfonos', N'Fairphone'),
        (N'Teléfonos', N'Google'),
        (N'Teléfonos', N'Honor'),
        (N'Teléfonos', N'HTC'),
        (N'Teléfonos', N'Huawei'),
        (N'Teléfonos', N'Infinix'),
        (N'Teléfonos', N'itel'),
        (N'Teléfonos', N'Lanix'),
        (N'Teléfonos', N'LG'),
        (N'Teléfonos', N'Meizu'),
        (N'Teléfonos', N'Motorola'),
        (N'Teléfonos', N'Nokia'),
        (N'Teléfonos', N'Nothing'),
        (N'Teléfonos', N'Nubia'),
        (N'Teléfonos', N'OnePlus'),
        (N'Teléfonos', N'OPPO'),
        (N'Teléfonos', N'realme'),
        (N'Teléfonos', N'Samsung'),
        (N'Teléfonos', N'Sony'),
        (N'Teléfonos', N'TCL'),
        (N'Teléfonos', N'Tecno'),
        (N'Teléfonos', N'vivo'),
        (N'Teléfonos', N'Xiaomi'),
        (N'Teléfonos', N'Zonda'),
        (N'Teléfonos', N'ZTE'),
        (N'Laptops', N'Acer'),
        (N'Laptops', N'Alienware'),
        (N'Laptops', N'Apple'),
        (N'Laptops', N'ASUS'),
        (N'Laptops', N'Chuwi'),
        (N'Laptops', N'Compaq'),
        (N'Laptops', N'Dell'),
        (N'Laptops', N'Dynabook'),
        (N'Laptops', N'Framework'),
        (N'Laptops', N'Fujitsu'),
        (N'Laptops', N'Gateway'),
        (N'Laptops', N'Gigabyte'),
        (N'Laptops', N'HP'),
        (N'Laptops', N'Huawei'),
        (N'Laptops', N'Lanix'),
        (N'Laptops', N'Lenovo'),
        (N'Laptops', N'LG'),
        (N'Laptops', N'Microsoft Surface'),
        (N'Laptops', N'MSI'),
        (N'Laptops', N'Panasonic'),
        (N'Laptops', N'Purism'),
        (N'Laptops', N'Razer'),
        (N'Laptops', N'Samsung'),
        (N'Laptops', N'System76'),
        (N'Laptops', N'Teclast'),
        (N'Laptops', N'Toshiba'),
        (N'Laptops', N'VAIO'),
        (N'Laptops', N'Xiaomi'),
        (N'Computadoras y componentes', N'AMD'),
        (N'Computadoras y componentes', N'Arctic'),
        (N'Computadoras y componentes', N'ASRock'),
        (N'Computadoras y componentes', N'ASUS'),
        (N'Computadoras y componentes', N'be quiet!'),
        (N'Computadoras y componentes', N'Cooler Master'),
        (N'Computadoras y componentes', N'Corsair'),
        (N'Computadoras y componentes', N'Crucial'),
        (N'Computadoras y componentes', N'DeepCool'),
        (N'Computadoras y componentes', N'Dell'),
        (N'Computadoras y componentes', N'EVGA'),
        (N'Computadoras y componentes', N'Fractal Design'),
        (N'Computadoras y componentes', N'Gigabyte'),
        (N'Computadoras y componentes', N'HP'),
        (N'Computadoras y componentes', N'Intel'),
        (N'Computadoras y componentes', N'Kingston'),
        (N'Computadoras y componentes', N'Lian Li'),
        (N'Computadoras y componentes', N'Logitech'),
        (N'Computadoras y componentes', N'MSI'),
        (N'Computadoras y componentes', N'Noctua'),
        (N'Computadoras y componentes', N'NVIDIA'),
        (N'Computadoras y componentes', N'NZXT'),
        (N'Computadoras y componentes', N'Razer'),
        (N'Computadoras y componentes', N'Samsung'),
        (N'Computadoras y componentes', N'Seagate'),
        (N'Computadoras y componentes', N'Seasonic'),
        (N'Computadoras y componentes', N'SK hynix'),
        (N'Computadoras y componentes', N'SteelSeries'),
        (N'Computadoras y componentes', N'Thermaltake'),
        (N'Computadoras y componentes', N'Western Digital');

    -- Solo crea vinculos ausentes; conserva el estado de los existentes.
    INSERT INTO dbo.CategoriaMarca (IdCategoria, IdMarca, Activa)
    SELECT c.IdCategoria, m.IdMarca, 1
    FROM @CategoriaMarca cm
    INNER JOIN dbo.Categoria c ON
        LTRIM(RTRIM(c.Nombre)) COLLATE Latin1_General_CI_AI =
        cm.Categoria COLLATE Latin1_General_CI_AI
    INNER JOIN dbo.Marca m ON
        LTRIM(RTRIM(m.Nombre)) COLLATE Latin1_General_CI_AI =
        cm.Marca COLLATE Latin1_General_CI_AI
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.CategoriaMarca x
        WHERE x.IdCategoria = c.IdCategoria
          AND x.IdMarca = m.IdMarca
    );

    -- Toda categoria oficial activa debe conservar al menos una opcion.
    IF EXISTS (
        SELECT 1
        FROM @CategoriasOficiales o
        INNER JOIN dbo.Categoria c ON
            LTRIM(RTRIM(c.Nombre)) COLLATE Latin1_General_CI_AI =
            o.Nombre COLLATE Latin1_General_CI_AI
        WHERE c.Activa = 1
          AND NOT EXISTS (
              SELECT 1
              FROM dbo.CategoriaMarca cm
              INNER JOIN dbo.Marca m ON m.IdMarca = cm.IdMarca
              WHERE cm.IdCategoria = c.IdCategoria
                AND cm.Activa = 1
                AND m.Activa = 1
          )
    )
        THROW 51000, 'Una categoria oficial activa quedo sin marcas disponibles.', 1;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT 'Marca' AS Entidad, COUNT(*) AS Total FROM dbo.Marca
UNION ALL SELECT 'Marca activa', COUNT(*) FROM dbo.Marca WHERE Activa = 1
UNION ALL SELECT 'CategoriaMarca', COUNT(*) FROM dbo.CategoriaMarca
UNION ALL SELECT 'CategoriaMarca activa', COUNT(*) FROM dbo.CategoriaMarca WHERE Activa = 1;

SELECT c.IdCategoria, c.Nombre,
       COUNT(DISTINCT CASE WHEN cm.Activa = 1 AND m.Activa = 1 THEN m.IdMarca END) AS MarcasActivas
FROM dbo.Categoria c
LEFT JOIN dbo.CategoriaMarca cm ON cm.IdCategoria = c.IdCategoria
LEFT JOIN dbo.Marca m ON m.IdMarca = cm.IdMarca
WHERE c.Activa = 1
GROUP BY c.IdCategoria, c.Nombre
ORDER BY c.Nombre;

SELECT COUNT(*) AS MarcasDuplicadasNormalizadas
FROM (
    SELECT LTRIM(RTRIM(Nombre)) COLLATE Latin1_General_CI_AI AS Normalizada
    FROM dbo.Marca
    GROUP BY LTRIM(RTRIM(Nombre)) COLLATE Latin1_General_CI_AI
    HAVING COUNT(*) > 1
) d;
