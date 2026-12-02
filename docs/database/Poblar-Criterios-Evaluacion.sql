-- GradeX - criterios descriptivos opcionales por categoria.
--
-- No modifica reglas de aprobacion, puntuaciones, ponderaciones ni umbrales.
-- Los 48 criterios se insertan como TEXTO, Obligatorio=0 y Activo=1.
-- No elimina ni actualiza criterios existentes. Es idempotente.
--
-- Ejecutar despues de las migraciones oficiales:
--   sqlcmd -S <servidor> -d GradeX_DevCloud -G -I -f 65001 -i docs/database/Poblar-Criterios-Evaluacion.sql

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @Criterios TABLE
    (
        Categoria nvarchar(200) NOT NULL,
        Nombre nvarchar(300) NOT NULL,
        Descripcion nvarchar(1000) NOT NULL,
        Orden smallint NOT NULL
    );

    INSERT INTO @Criterios (Categoria, Nombre, Descripcion, Orden) VALUES
        (N'Sneakers', N'Autenticidad', N'Revisar la coherencia general de marca, modelo, etiquetas y acabados observables.', 1),
        (N'Sneakers', N'Materiales', N'Revisar el tipo, la textura y el estado de los materiales del upper y del forro.', 2),
        (N'Sneakers', N'Costuras', N'Revisar alineacion, simetria y estado de las costuras visibles.', 3),
        (N'Sneakers', N'Suela', N'Revisar desgaste, adherencia, flexibilidad y estado general de la suela.', 4),
        (N'Sneakers', N'Etiquetado', N'Revisar etiquetas, talla, codigo de modelo y detalles de identificacion.', 5),
        (N'Sneakers', N'Conservacion', N'Registrar limpieza, manchas, deformaciones y signos de uso.', 6),

        (N'Ropa', N'Autenticidad', N'Revisar la coherencia general de marca, modelo, etiquetas y acabados observables.', 1),
        (N'Ropa', N'Tejido', N'Revisar composicion visible, textura, elasticidad y estado del tejido.', 2),
        (N'Ropa', N'Costuras', N'Revisar alineacion, remates y estado de las costuras.', 3),
        (N'Ropa', N'Etiquetado', N'Revisar etiquetas, talla, composicion declarada y detalles de identificacion.', 4),
        (N'Ropa', N'Acabados', N'Revisar cremalleras, botones, ojales, forros y detalles de confeccion.', 5),
        (N'Ropa', N'Conservacion', N'Registrar manchas, desgaste, deformaciones y signos de uso.', 6),

        (N'Coleccionables', N'Autenticidad', N'Revisar la coherencia general de marca, licencia, sellos y acabados observables.', 1),
        (N'Coleccionables', N'Integridad', N'Revisar piezas completas, uniones, articulaciones y elementos faltantes.', 2),
        (N'Coleccionables', N'Acabados', N'Revisar pintura, modelado, detalles y estado de los acabados.', 3),
        (N'Coleccionables', N'Empaque', N'Revisar estado, integridad y coincidencia del empaque con la pieza.', 4),
        (N'Coleccionables', N'Accesorios', N'Revisar presencia y estado de accesorios, bases y piezas adicionales.', 5),
        (N'Coleccionables', N'Identificacion', N'Revisar numeracion, edicion, sellos y marcas de identificacion visibles.', 6),

        (N'TCG', N'Autenticidad', N'Revisar la coherencia general de impresion, simbolos, texto y acabados observables.', 1),
        (N'TCG', N'Centrado', N'Revisar el centrado de la impresion respecto al borde de la carta.', 2),
        (N'TCG', N'Esquinas', N'Revisar forma, desgaste y estado de las esquinas.', 3),
        (N'TCG', N'Bordes', N'Revisar desgaste, marcas y estado de los bordes.', 4),
        (N'TCG', N'Superficie', N'Revisar rayones, manchas, pliegues y estado de la superficie.', 5),
        (N'TCG', N'Conservacion', N'Registrar fundas, almacenamiento y signos de manipulacion.', 6),

        (N'Consolas', N'Funcionamiento', N'Revisar encendido, navegacion y funcionamiento general observable.', 1),
        (N'Consolas', N'Estado fisico', N'Revisar carcasa, botones, ranuras y signos de uso.', 2),
        (N'Consolas', N'Conectividad', N'Revisar puertos, conexion inalambrica y emparejamiento cuando aplique.', 3),
        (N'Consolas', N'Almacenamiento', N'Revisar capacidad disponible y estado del almacenamiento cuando aplique.', 4),
        (N'Consolas', N'Temperatura', N'Registrar comportamiento termico y ruido durante una prueba breve.', 5),
        (N'Consolas', N'Accesorios', N'Revisar presencia y estado de controles, cables y accesorios incluidos.', 6),

        (N'Telefonos', N'Estado fisico', N'Revisar carcasa, botones, biseles y signos de uso.', 1),
        (N'Telefonos', N'Pantalla', N'Revisar visualizacion, tactil, brillo y defectos visibles.', 2),
        (N'Telefonos', N'Bateria', N'Registrar estado reportado y comportamiento observable de carga.', 3),
        (N'Telefonos', N'Camaras', N'Revisar funcionamiento y calidad observable de camaras y flash.', 4),
        (N'Telefonos', N'Conectividad', N'Revisar Wi-Fi, Bluetooth, datos y puertos cuando aplique.', 5),
        (N'Telefonos', N'Identificacion', N'Revisar modelo, etiquetas y datos de identificacion visibles.', 6),

        (N'Laptops', N'Estado fisico', N'Revisar carcasa, bisagras, botones y signos de uso.', 1),
        (N'Laptops', N'Rendimiento', N'Registrar comportamiento observable en una prueba breve de uso.', 2),
        (N'Laptops', N'Pantalla y teclado', N'Revisar visualizacion, tactil, teclas y touchpad.', 3),
        (N'Laptops', N'Bateria', N'Registrar estado reportado y comportamiento observable de carga.', 4),
        (N'Laptops', N'Almacenamiento', N'Revisar capacidad disponible y estado observable del almacenamiento.', 5),
        (N'Laptops', N'Puertos', N'Revisar puertos, conectores y funciones disponibles.', 6),

        (N'Computadoras y componentes', N'Funcionamiento', N'Revisar encendido, deteccion y funcionamiento general observable.', 1),
        (N'Computadoras y componentes', N'Integridad', N'Revisar piezas completas, conectores y signos de dano.', 2),
        (N'Computadoras y componentes', N'Rendimiento', N'Registrar comportamiento observable en una prueba breve de uso.', 3),
        (N'Computadoras y componentes', N'Temperaturas', N'Registrar comportamiento termico y ruido durante una prueba breve.', 4),
        (N'Computadoras y componentes', N'Compatibilidad', N'Revisar compatibilidad observable con el equipo o la instalacion.', 5),
        (N'Computadoras y componentes', N'Identificacion', N'Revisar modelo, etiquetas y datos de identificacion visibles.', 6);

    INSERT INTO dbo.CriterioEvaluacion
        (IdCategoria, Nombre, Descripcion, TipoDato, Obligatorio, Orden, Activo)
    SELECT c.IdCategoria, x.Nombre, x.Descripcion, N'TEXTO', 0, x.Orden, 1
    FROM @Criterios x
    INNER JOIN dbo.Categoria c ON
        LTRIM(RTRIM(c.Nombre)) COLLATE Latin1_General_CI_AI =
        x.Categoria COLLATE Latin1_General_CI_AI
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.CriterioEvaluacion ce
        WHERE ce.IdCategoria = c.IdCategoria
          AND ce.Nombre COLLATE Latin1_General_CI_AI = x.Nombre COLLATE Latin1_General_CI_AI
    );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT COUNT(*) AS TotalCriterios, SUM(CASE WHEN Obligatorio = 1 THEN 1 ELSE 0 END) AS Obligatorios
FROM dbo.CriterioEvaluacion;

SELECT c.Nombre AS Categoria, COUNT(ce.IdCriterio) AS Criterios,
       SUM(CASE WHEN ce.Obligatorio = 1 THEN 1 ELSE 0 END) AS Obligatorios
FROM dbo.Categoria c
LEFT JOIN dbo.CriterioEvaluacion ce ON ce.IdCategoria = c.IdCategoria
GROUP BY c.Nombre
ORDER BY c.Nombre;
