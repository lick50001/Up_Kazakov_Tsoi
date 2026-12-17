-- phpMyAdmin SQL Dump
-- version 5.2.0
-- https://www.phpmyadmin.net/
--
-- Хост: 127.0.0.1:3306
-- Время создания: Дек 17 2026 г., 11:32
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
  `ExcuseStatus` varchar(50) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

--
-- Дамп данных таблицы `AttendanceRecords`
--

INSERT INTO `AttendanceRecords` (`Id`, `IdLesson`, `IdStudent`, `Status`, `CheckInTime`, `IsRecovered`, `LastUpdated`, `ExcuseStatus`) VALUES
(8, 13, 5, 'Absent', NULL, 0, '2026-12-17 11:07:20', '1'),
(9, 13, 1, 'Absent', '2026-12-17 12:40:02', 0, '2026-12-17 11:07:23', '1'),
(10, 11, 5, 'Absent', NULL, 0, '2026-12-17 11:07:25', '1'),
(11, 11, 1, 'Absent', NULL, 0, '2026-12-17 12:39:46', NULL),
(12, 12, 5, 'Absent', NULL, 0, '2026-12-17 11:07:26', '1'),
(13, 12, 1, 'Present', '2026-12-17 12:39:53', 0, '2026-12-17 13:08:32', NULL);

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
(6, 1, NULL, 'fb1d894c2e2d4981ae6c42bf8cad0235', 'Initial', '2026-12-15 13:14:32', '2026-12-15 13:24:32', 0),
(7, 4, NULL, '86b05aea69694e119a44237bd80ef7e1', 'Initial', '2026-12-17 11:04:32', '2026-12-17 11:14:32', 0),
(8, 14, NULL, 'be7b5fab83ed42b78c9d7786b275ae98', 'Initial', '2026-12-17 11:55:04', '2026-12-17 12:05:04', 0),
(9, 14, 1, '1781b385dc6c4959bfb8136b3d37bced', 'RandomCheck', '2026-12-17 11:56:12', '2026-12-17 11:56:42', 1),
(10, 13, NULL, 'c13a9ac834644154bd25bd5171bfe901', 'Initial', '2026-12-17 12:39:42', '2026-12-17 12:49:42', 0),
(11, 11, NULL, '462a716b239041cb97fc8f2016fde787', 'Initial', '2026-12-17 12:39:46', '2026-12-17 12:49:46', 0),
(12, 12, NULL, '3154d0f1746c470dafc3f6661cd554f8', 'Initial', '2026-12-17 12:39:48', '2026-12-17 12:49:48', 0),
(13, 13, NULL, '4947a3a71d8141ce9006eeaf0c22f8f7', 'Initial', '2026-12-17 12:39:59', '2026-12-17 12:49:59', 0),
(14, 13, 1, '6d667540387f41888de804d12c8c470f', 'RandomCheck', '2026-12-17 12:41:01', '2026-12-17 12:41:31', 1),
(15, 13, NULL, 'e5bc7eae6f7e4f08a2c84ded661a3a35', 'Initial', '2026-12-17 13:08:11', '2026-12-17 13:18:11', 0),
(16, 11, NULL, 'cca24467b32c4c62aff84113d83a7b1a', 'Initial', '2026-12-17 13:08:18', '2026-12-17 13:18:18', 0),
(17, 12, NULL, '335e360c7f76499880049eb1afd44f50', 'Initial', '2026-12-17 13:08:20', '2026-12-17 13:18:20', 0),
(18, 12, NULL, '60fa10cf4e934ed1855d5cae4291bc47', 'Initial', '2026-12-17 13:08:30', '2026-12-17 13:18:30', 0),
(19, 13, NULL, '9a2035ccf9e74e3988205ef482c9bc25', 'Initial', '2026-12-17 13:09:37', '2026-12-17 13:19:37', 0),
(20, 13, 5, 'e06d09b6164d427b904e33ea031ccd9e', 'ManualRecovery', '2026-12-17 13:09:50', '2026-12-17 13:10:20', 0),
(21, 13, 1, 'a57059c49f9c4c48bfc55ccbb1652061', 'ManualRecovery', '2026-12-17 13:09:55', '2026-12-17 13:10:25', 0);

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
(5, NULL),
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
  MODIFY `Id` int NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=14;

--
-- AUTO_INCREMENT для таблицы `QrTokens`
--
ALTER TABLE `QrTokens`
  MODIFY `Id` int NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=22;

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
