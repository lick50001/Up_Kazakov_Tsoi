-- phpMyAdmin SQL Dump
-- version 5.2.0
-- https://www.phpmyadmin.net/
--
-- Хост: 127.0.0.1:3306
-- Время создания: Дек 11 2026 г., 14:21
-- Версия сервера: 8.0.30
-- Версия PHP: 8.1.9

SET SQL_MODE = "NO_AUTO_VALUE_ON_ZERO";
START TRANSACTION;
SET time_zone = "+00:00";


/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!40101 SET NAMES utf8mb4 */;

--
-- База данных: `AttendanceDB`
--

-- --------------------------------------------------------

--
-- Структура таблицы `AttendanceRecords`
--

CREATE TABLE `AttendanceRecords` (
  `Id` int NOT NULL,
  `IdSession` int NOT NULL,
  `IdStudent` int NOT NULL,
  `Status` enum('Present','Absent') COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'Absent',
  `CheckInTime` datetime DEFAULT NULL,
  `IsRecovered` tinyint(1) NOT NULL DEFAULT '0',
  `LastUpdated` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- --------------------------------------------------------

--
-- Структура таблицы `AttendanceSessions`
--

CREATE TABLE `AttendanceSessions` (
  `Id` int NOT NULL,
  `IdTeacher` int NOT NULL,
  `IdDiscipline` int NOT NULL,
  `StartTime` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `EndTime` datetime DEFAULT NULL,
  `Status` enum('Active','Finished') COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'Active'
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- --------------------------------------------------------

--
-- Структура таблицы `Disciplines`
--

CREATE TABLE `Disciplines` (
  `Id` int NOT NULL,
  `Name` varchar(150) COLLATE utf8mb4_unicode_ci NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

--
-- Дамп данных таблицы `Disciplines`
--

INSERT INTO `Disciplines` (`Id`, `Name`) VALUES
(1, 'МДК.01.01 Разработка программных модулей'),
(2, 'МДК.02.02 Инструментальные средства разработки ПО');

-- --------------------------------------------------------

--
-- Структура таблицы `Groups`
--

CREATE TABLE `Groups` (
  `Id` int NOT NULL,
  `Name` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

--
-- Дамп данных таблицы `Groups`
--

INSERT INTO `Groups` (`Id`, `Name`) VALUES
(1, 'ИСП-23-1');

-- --------------------------------------------------------

--
-- Структура таблицы `QrTokens`
--

CREATE TABLE `QrTokens` (
  `Id` int NOT NULL,
  `IdSession` int NOT NULL,
  `IdTargetStudent` int DEFAULT NULL,
  `Token` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `TokenType` enum('Initial','RandomCheck','ManualRecovery') COLLATE utf8mb4_unicode_ci NOT NULL,
  `CreatedAt` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `ExpiresAt` datetime NOT NULL,
  `IsUsed` tinyint(1) NOT NULL DEFAULT '0'
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- --------------------------------------------------------

--
-- Структура таблицы `SessionGroups`
--

CREATE TABLE `SessionGroups` (
  `IdSession` int NOT NULL,
  `IdGroup` int NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- --------------------------------------------------------

--
-- Структура таблицы `Students`
--

CREATE TABLE `Students` (
  `Id` int NOT NULL,
  `IdGroup` int NOT NULL,
  `Name` varchar(150) COLLATE utf8mb4_unicode_ci NOT NULL,
  `Login` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `Hash_password` varchar(255) COLLATE utf8mb4_unicode_ci NOT NULL,
  `DeviceId` varchar(100) COLLATE utf8mb4_unicode_ci DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

--
-- Дамп данных таблицы `Students`
--

INSERT INTO `Students` (`Id`, `IdGroup`, `Name`, `Login`, `Hash_password`, `DeviceId`) VALUES
(1, 1, 'Аликин Лев', 'alikin', '123456', NULL),
(2, 1, 'Бартова Елизавета', 'bartova', '123456', NULL),
(3, 1, 'Белослудцева Яна', 'belosludtseva', '123456', NULL),
(4, 1, 'Богданов Вадим', 'bogdanov', '123456', NULL),
(5, 1, 'Братчиков Максим', 'bratchikov', '123456', NULL),
(6, 1, 'Гафиуллин Марсель', 'gafiullin_m', '123456', NULL),
(7, 1, 'Гафиуллин Эльдар', 'gafiullin_e', '123456', NULL),
(8, 1, 'Гончарова Анастасия', 'goncharova', '123456', NULL),
(9, 1, 'Закурин Дан\n\n\nил', 'zakurin', '123456', NULL),
(10, 1, 'Казаков Михаил', 'kazakov', '123456', NULL),
(11, 1, 'Климов Степан', 'klimov', '123456', NULL),
(12, 1, 'Князев Арсений', 'knyazev', '123456', NULL),
(13, 1, 'Коневский Богдан', 'konevskiy', '123456', NULL),
(14, 1, 'Котылко Анастасия', 'kotylko', '123456', NULL),
(15, 1, 'Крюков Матвей', 'kryukov', '123456', NULL),
(16, 1, 'Мацкевич Влад', 'matskevich', '123456', NULL),
(17, 1, 'Мыльников Михаил', 'mylnikov', '123456', NULL),
(18, 1, 'Осенников Евгений', 'osennikov', '123456', NULL),
(19, 1, 'Пешин Григорий', 'peshin', '123456', NULL),
(20, 1, 'Сабитов Назир', 'sabitov', '123456', NULL),
(21, 1, 'Смертина Екатерина', 'smertina', '123456', NULL),
(22, 1, 'Ходжиев Дамир', 'khodzhiev', '123456', NULL),
(23, 1, 'Цой Кирилл', 'tsoy', '123456', NULL),
(24, 1, 'Шаповалов Дмитрий', 'shapovalov', '123456', NULL),
(25, 1, 'Шашин Алексей', 'shashin', '123456', NULL),
(26, 1, 'Ширинкин Иван', 'shirinkin', '123456', NULL);

-- --------------------------------------------------------

--
-- Структура таблицы `TeacherDisciplines`
--

CREATE TABLE `TeacherDisciplines` (
  `IdTeacher` int NOT NULL,
  `IdDiscipline` int NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

--
-- Дамп данных таблицы `TeacherDisciplines`
--

INSERT INTO `TeacherDisciplines` (`IdTeacher`, `IdDiscipline`) VALUES
(1, 1),
(1, 2);

-- --------------------------------------------------------

--
-- Структура таблицы `Teachers`
--

CREATE TABLE `Teachers` (
  `Id` int NOT NULL,
  `Name` varchar(150) COLLATE utf8mb4_unicode_ci NOT NULL,
  `Phone` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `Hash_password` varchar(255) COLLATE utf8mb4_unicode_ci NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

--
-- Дамп данных таблицы `Teachers`
--

INSERT INTO `Teachers` (`Id`, `Name`, `Phone`, `Hash_password`) VALUES
(1, 'Ощепков Александр Олегович', 'oshchepkov', '123456');

--
-- Индексы сохранённых таблиц
--

--
-- Индексы таблицы `AttendanceRecords`
--
ALTER TABLE `AttendanceRecords`
  ADD PRIMARY KEY (`Id`),
  ADD UNIQUE KEY `UQ_Session_Student` (`IdSession`,`IdStudent`),
  ADD KEY `FK_Records_Students` (`IdStudent`);

--
-- Индексы таблицы `AttendanceSessions`
--
ALTER TABLE `AttendanceSessions`
  ADD PRIMARY KEY (`Id`),
  ADD KEY `FK_Sessions_Teachers` (`IdTeacher`),
  ADD KEY `FK_Sessions_Disciplines` (`IdDiscipline`);

--
-- Индексы таблицы `Disciplines`
--
ALTER TABLE `Disciplines`
  ADD PRIMARY KEY (`Id`);

--
-- Индексы таблицы `Groups`
--
ALTER TABLE `Groups`
  ADD PRIMARY KEY (`Id`),
  ADD UNIQUE KEY `Name` (`Name`);

--
-- Индексы таблицы `QrTokens`
--
ALTER TABLE `QrTokens`
  ADD PRIMARY KEY (`Id`),
  ADD UNIQUE KEY `Token` (`Token`),
  ADD KEY `FK_QrTokens_Sessions` (`IdSession`),
  ADD KEY `FK_QrTokens_Students` (`IdTargetStudent`);

--
-- Индексы таблицы `SessionGroups`
--
ALTER TABLE `SessionGroups`
  ADD PRIMARY KEY (`IdSession`,`IdGroup`),
  ADD KEY `FK_SessionGroups_Groups` (`IdGroup`);

--
-- Индексы таблицы `Students`
--
ALTER TABLE `Students`
  ADD PRIMARY KEY (`Id`),
  ADD UNIQUE KEY `Login` (`Login`),
  ADD UNIQUE KEY `DeviceId` (`DeviceId`),
  ADD KEY `FK_Students_Groups` (`IdGroup`);

--
-- Индексы таблицы `TeacherDisciplines`
--
ALTER TABLE `TeacherDisciplines`
  ADD PRIMARY KEY (`IdTeacher`,`IdDiscipline`),
  ADD KEY `FK_TeacherDisciplines_Disciplines` (`IdDiscipline`);

--
-- Индексы таблицы `Teachers`
--
ALTER TABLE `Teachers`
  ADD PRIMARY KEY (`Id`),
  ADD UNIQUE KEY `Login` (`Phone`);

--
-- AUTO_INCREMENT для сохранённых таблиц
--

--
-- AUTO_INCREMENT для таблицы `AttendanceRecords`
--
ALTER TABLE `AttendanceRecords`
  MODIFY `Id` int NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT для таблицы `AttendanceSessions`
--
ALTER TABLE `AttendanceSessions`
  MODIFY `Id` int NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT для таблицы `Disciplines`
--
ALTER TABLE `Disciplines`
  MODIFY `Id` int NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=7;

--
-- AUTO_INCREMENT для таблицы `Groups`
--
ALTER TABLE `Groups`
  MODIFY `Id` int NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=3;

--
-- AUTO_INCREMENT для таблицы `QrTokens`
--
ALTER TABLE `QrTokens`
  MODIFY `Id` int NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT для таблицы `Students`
--
ALTER TABLE `Students`
  MODIFY `Id` int NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=27;

--
-- AUTO_INCREMENT для таблицы `Teachers`
--
ALTER TABLE `Teachers`
  MODIFY `Id` int NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=3;

--
-- Ограничения внешнего ключа сохраненных таблиц
--

--
-- Ограничения внешнего ключа таблицы `AttendanceRecords`
--
ALTER TABLE `AttendanceRecords`
  ADD CONSTRAINT `FK_Records_Sessions` FOREIGN KEY (`IdSession`) REFERENCES `AttendanceSessions` (`Id`) ON DELETE CASCADE,
  ADD CONSTRAINT `FK_Records_Students` FOREIGN KEY (`IdStudent`) REFERENCES `Students` (`Id`);

--
-- Ограничения внешнего ключа таблицы `AttendanceSessions`
--
ALTER TABLE `AttendanceSessions`
  ADD CONSTRAINT `FK_Sessions_Disciplines` FOREIGN KEY (`IdDiscipline`) REFERENCES `Disciplines` (`Id`),
  ADD CONSTRAINT `FK_Sessions_Teachers` FOREIGN KEY (`IdTeacher`) REFERENCES `Teachers` (`Id`);

--
-- Ограничения внешнего ключа таблицы `QrTokens`
--
ALTER TABLE `QrTokens`
  ADD CONSTRAINT `FK_QrTokens_Sessions` FOREIGN KEY (`IdSession`) REFERENCES `AttendanceSessions` (`Id`) ON DELETE CASCADE,
  ADD CONSTRAINT `FK_QrTokens_Students` FOREIGN KEY (`IdTargetStudent`) REFERENCES `Students` (`Id`);

--
-- Ограничения внешнего ключа таблицы `SessionGroups`
--
ALTER TABLE `SessionGroups`
  ADD CONSTRAINT `FK_SessionGroups_Groups` FOREIGN KEY (`IdGroup`) REFERENCES `Groups` (`Id`),
  ADD CONSTRAINT `FK_SessionGroups_Sessions` FOREIGN KEY (`IdSession`) REFERENCES `AttendanceSessions` (`Id`) ON DELETE CASCADE;

--
-- Ограничения внешнего ключа таблицы `Students`
--
ALTER TABLE `Students`
  ADD CONSTRAINT `FK_Students_Groups` FOREIGN KEY (`IdGroup`) REFERENCES `Groups` (`Id`);

--
-- Ограничения внешнего ключа таблицы `TeacherDisciplines`
--
ALTER TABLE `TeacherDisciplines`
  ADD CONSTRAINT `FK_TeacherDisciplines_Disciplines` FOREIGN KEY (`IdDiscipline`) REFERENCES `Disciplines` (`Id`) ON DELETE CASCADE,
  ADD CONSTRAINT `FK_TeacherDisciplines_Teachers` FOREIGN KEY (`IdTeacher`) REFERENCES `Teachers` (`Id`) ON DELETE CASCADE;
COMMIT;

/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
