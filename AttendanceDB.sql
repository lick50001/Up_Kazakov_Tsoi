-- phpMyAdmin SQL Dump
-- version 5.2.0
-- https://www.phpmyadmin.net/
--
-- Хост: 127.0.0.1:3306
-- Время создания: Дек 18 2026 г., 16:41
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
  `ExcuseStatus` int DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

--
-- Дамп данных таблицы `AttendanceRecords`
--

INSERT INTO `AttendanceRecords` (`Id`, `IdLesson`, `IdStudent`, `Status`, `CheckInTime`, `IsRecovered`, `LastUpdated`, `ExcuseStatus`) VALUES
(34, 18, 4, 'Absent', NULL, 0, '2026-12-18 18:38:50', NULL),
(35, 18, 6, 'Absent', NULL, 0, '2026-12-18 18:38:51', NULL),
(36, 18, 5, 'Absent', NULL, 0, '2026-12-18 18:38:51', NULL),
(37, 18, 7, 'Present', '2026-12-18 18:39:10', 0, '2026-12-18 18:40:24', NULL);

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
(21, 13, 1, 'a57059c49f9c4c48bfc55ccbb1652061', 'ManualRecovery', '2026-12-17 13:09:55', '2026-12-17 13:10:25', 0),
(22, 634, NULL, 'b6bcbece8827456fa4327b0426f169a2', 'Initial', '2026-12-18 16:19:29', '2026-12-18 16:29:29', 0),
(23, 634, 4, '6441b03344df4ff7b35142ab8523c006', 'ManualRecovery', '2026-12-18 16:19:49', '2026-12-18 16:20:19', 1),
(24, 634, 7, '8777ce8230cd4d0aa711b7d2ea425abc', 'ManualRecovery', '2026-12-18 16:20:15', '2026-12-18 16:20:45', 0),
(25, 635, NULL, '898786b694d543f5b59dc4bc1b16b9ab', 'Initial', '2026-12-18 16:21:02', '2026-12-18 16:31:02', 0),
(26, 635, 4, '8ae421a1189748f48f448cae2ae3354c', 'RandomCheck', '2026-12-18 16:22:18', '2026-12-18 16:22:48', 1),
(27, 635, 7, '97196506a00248609df12409564922e2', 'ManualRecovery', '2026-12-18 16:23:02', '2026-12-18 16:23:32', 0),
(28, 635, 4, '903f39a5d5f5408993487fdea4b6b633', 'ManualRecovery', '2026-12-18 16:23:11', '2026-12-18 16:23:41', 1),
(29, 634, NULL, '1def19d6fb3a47d4b3b9b3eb9dfa778b', 'Initial', '2026-12-18 16:38:35', '2026-12-18 16:48:35', 0),
(30, 634, 7, '2c221067e7df44ed93302ac80690e40d', 'RandomCheck', '2026-12-18 16:39:43', '2026-12-18 16:40:13', 1),
(31, 634, 4, '0c45cfd37ea646bda96292ccd08d97dd', 'RandomCheck', '2026-12-18 16:40:20', '2026-12-18 16:40:50', 0),
(32, 634, NULL, '55c975d644024f57942d222c46bea22d', 'Initial', '2026-12-18 16:43:07', '2026-12-18 16:53:07', 0),
(33, 634, NULL, '24805af3c5a040ff8a31bc770401ddc1', 'Initial', '2026-12-18 16:55:39', '2026-12-18 17:05:39', 0),
(34, 634, NULL, '9f3f6afb6131421e865d72614d5c99b5', 'Initial', '2026-12-18 16:59:35', '2026-12-18 17:09:35', 0),
(35, 634, 4, 'b55e4e28b4214c3abc9c631f9f69e72b', 'RandomCheck', '2026-12-18 17:00:41', '2026-12-18 17:01:11', 1),
(36, 634, 7, '850977359cd044088344e368e7cddcbc', 'RandomCheck', '2026-12-18 17:01:15', '2026-12-18 17:01:45', 1),
(37, 634, 7, 'e506176e219b438295bf22706a90a059', 'ManualRecovery', '2026-12-18 17:05:33', '2026-12-18 17:06:03', 1),
(38, 634, 6, '9e0b35d082f944e9a19bd1d2dbde8b45', 'ManualRecovery', '2026-12-18 17:31:01', '2026-12-18 17:31:31', 0),
(39, 634, 6, '9bbac10b2f8a42e38897bdab5a6b05a6', 'ManualRecovery', '2026-12-18 17:31:09', '2026-12-18 17:31:39', 0),
(40, 634, 4, '88224d94dd0a4b2e89e9cec3e5484d7d', 'ManualRecovery', '2026-12-18 17:31:10', '2026-12-18 17:31:40', 1),
(41, 634, NULL, '6c2bfdb603b44874a58f2cfb87063386', 'Initial', '2026-12-18 18:11:31', '2026-12-18 18:21:31', 0),
(42, 635, NULL, '8e07cb57f5444ebf98b4aa4002348f02', 'Initial', '2026-12-18 18:12:04', '2026-12-18 18:22:04', 0),
(43, 636, NULL, '79fe214fedd1450cb37bed3e2ff90e9e', 'Initial', '2026-12-18 18:12:41', '2026-12-18 18:22:41', 0),
(44, 18, NULL, 'e6651d509b7d4d32a6b9e0ce4909bcd1', 'Initial', '2026-12-18 18:38:51', '2026-12-18 18:48:51', 0),
(45, 18, 7, '45841996de924f3dbc8a1c1d52c01b2f', 'RandomCheck', '2026-12-18 18:40:01', '2026-12-18 18:40:31', 1);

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
(1, NULL),
(5, NULL),
(6, NULL),
(4, '48a625f2-103c-498a-addf-a0ecb0f84e56'),
(7, 'd36db34d-625c-4efd-8a46-dd106e2d9a32');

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
  MODIFY `Id` int NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=38;

--
-- AUTO_INCREMENT для таблицы `QrTokens`
--
ALTER TABLE `QrTokens`
  MODIFY `Id` int NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=46;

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
