-- phpMyAdmin SQL Dump
-- version 5.2.0
-- https://www.phpmyadmin.net/
--
-- Хост: 127.0.0.1:3306
-- Время создания: Дек 15 2026 г., 11:42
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
  `IdLesson` int NOT NULL,
  `IdStudent` int NOT NULL,
  `Status` enum('Present','Absent') CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'Absent',
  `CheckInTime` datetime DEFAULT NULL,
  `IsRecovered` tinyint(1) NOT NULL DEFAULT '0',
  `LastUpdated` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  `ExcuseStatus` varchar(50) COLLATE utf8mb4_unicode_ci DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

--
-- Дамп данных таблицы `AttendanceRecords`
--

INSERT INTO `AttendanceRecords` (`Id`, `IdLesson`, `IdStudent`, `Status`, `CheckInTime`, `IsRecovered`, `LastUpdated`, `ExcuseStatus`) VALUES
(1, 1, 1, 'Present', '2026-12-15 13:14:37', 0, '2026-12-15 13:14:37', NULL),
(2, 1, 2, 'Absent', NULL, 0, '2026-12-15 12:30:12', NULL),
(3, 1, 3, 'Absent', NULL, 0, '2026-12-15 12:30:12', NULL);

-- --------------------------------------------------------

--
-- Структура таблицы `QrTokens`
--

CREATE TABLE `QrTokens` (
  `Id` int NOT NULL,
  `IdLesson` int NOT NULL,
  `IdTargetStudent` int DEFAULT NULL,
  `Token` varchar(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci NOT NULL,
  `TokenType` enum('Initial','RandomCheck','ManualRecovery') CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci NOT NULL,
  `CreatedAt` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `ExpiresAt` datetime NOT NULL,
  `IsUsed` tinyint(1) NOT NULL DEFAULT '0'
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

--
-- Дамп данных таблицы `QrTokens`
--

INSERT INTO `QrTokens` (`Id`, `IdLesson`, `IdTargetStudent`, `Token`, `TokenType`, `CreatedAt`, `ExpiresAt`, `IsUsed`) VALUES
(1, 1, NULL, '7b0a66917962418b88db033e9ff5ab73', 'Initial', '2026-12-15 12:30:12', '2026-12-15 12:40:12', 0),
(2, 1, NULL, '847e33dd504c4a7389f93b4e028240f4', 'Initial', '2026-12-15 12:30:25', '2026-12-15 12:40:25', 0),
(3, 1, NULL, '73a830b578fc46a38624cf0517f9e48a', 'Initial', '2026-12-15 12:36:01', '2026-12-15 12:46:01', 0),
(4, 1, NULL, 'e4823674cc6b4c83ba8850f90b204b1f', 'Initial', '2026-12-15 12:39:45', '2026-12-15 12:49:45', 0),
(5, 1, NULL, '83196a4133d0414886a61ff8d9e4db29', 'Initial', '2026-12-15 12:50:56', '2026-12-15 13:00:56', 0),
(6, 1, NULL, 'fb1d894c2e2d4981ae6c42bf8cad0235', 'Initial', '2026-12-15 13:14:32', '2026-12-15 13:24:32', 0);

-- --------------------------------------------------------

--
-- Структура таблицы `StudentDevices`
--

CREATE TABLE `StudentDevices` (
  `IdStudent` int NOT NULL,
  `DeviceId` varchar(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

--
-- Дамп данных таблицы `StudentDevices`
--

INSERT INTO `StudentDevices` (`IdStudent`, `DeviceId`) VALUES
(2, NULL),
(3, NULL),
(1, '48a625f2-103c-498a-addf-a0ecb0f84e56');

-- --------------------------------------------------------

--
-- Структура таблицы `TeacherAuth`
--

CREATE TABLE `TeacherAuth` (
  `IdTeacher` int NOT NULL,
  `Hash_password` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

--
-- Индексы сохранённых таблиц
--

--
-- Индексы таблицы `AttendanceRecords`
--
ALTER TABLE `AttendanceRecords`
  ADD PRIMARY KEY (`Id`),
  ADD UNIQUE KEY `UQ_Lesson_Student` (`IdLesson`,`IdStudent`),
  ADD KEY `FK_Records_StudentDevices` (`IdStudent`);

--
-- Индексы таблицы `QrTokens`
--
ALTER TABLE `QrTokens`
  ADD PRIMARY KEY (`Id`),
  ADD UNIQUE KEY `Token` (`Token`),
  ADD KEY `FK_QrTokens_StudentDevices` (`IdTargetStudent`);

--
-- Индексы таблицы `StudentDevices`
--
ALTER TABLE `StudentDevices`
  ADD PRIMARY KEY (`IdStudent`),
  ADD UNIQUE KEY `DeviceId` (`DeviceId`);

--
-- Индексы таблицы `TeacherAuth`
--
ALTER TABLE `TeacherAuth`
  ADD PRIMARY KEY (`IdTeacher`);

--
-- AUTO_INCREMENT для сохранённых таблиц
--

--
-- AUTO_INCREMENT для таблицы `AttendanceRecords`
--
ALTER TABLE `AttendanceRecords`
  MODIFY `Id` int NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=4;

--
-- AUTO_INCREMENT для таблицы `QrTokens`
--
ALTER TABLE `QrTokens`
  MODIFY `Id` int NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=7;

--
-- Ограничения внешнего ключа сохраненных таблиц
--

--
-- Ограничения внешнего ключа таблицы `AttendanceRecords`
--
ALTER TABLE `AttendanceRecords`
  ADD CONSTRAINT `FK_Records_StudentDevices` FOREIGN KEY (`IdStudent`) REFERENCES `StudentDevices` (`IdStudent`);

--
-- Ограничения внешнего ключа таблицы `QrTokens`
--
ALTER TABLE `QrTokens`
  ADD CONSTRAINT `FK_QrTokens_StudentDevices` FOREIGN KEY (`IdTargetStudent`) REFERENCES `StudentDevices` (`IdStudent`);
COMMIT;

/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
