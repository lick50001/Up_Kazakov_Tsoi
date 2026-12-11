-- phpMyAdmin SQL Dump
-- version 5.2.0
-- https://www.phpmyadmin.net/
--
-- Хост: 127.0.0.1:3306
-- Время создания: Дек 11 2026 г., 16:37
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
  `Status` enum('Present','Absent') COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'Absent',
  `CheckInTime` datetime DEFAULT NULL,
  `IsRecovered` tinyint(1) NOT NULL DEFAULT '0',
  `LastUpdated` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- --------------------------------------------------------

--
-- Структура таблицы `QrTokens`
--

CREATE TABLE `QrTokens` (
  `Id` int NOT NULL,
  `IdLesson` int NOT NULL,
  `IdTargetStudent` int DEFAULT NULL,
  `Token` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `TokenType` enum('Initial','RandomCheck','ManualRecovery') COLLATE utf8mb4_unicode_ci NOT NULL,
  `CreatedAt` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `ExpiresAt` datetime NOT NULL,
  `IsUsed` tinyint(1) NOT NULL DEFAULT '0'
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- --------------------------------------------------------

--
-- Структура таблицы `StudentDevices`
--

CREATE TABLE `StudentDevices` (
  `IdStudent` int NOT NULL,
  `DeviceId` varchar(100) COLLATE utf8mb4_unicode_ci DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- --------------------------------------------------------

--
-- Структура таблицы `TeacherAuth`
--

CREATE TABLE `TeacherAuth` (
  `IdTeacher` int NOT NULL,
  `Hash_password` varchar(255) COLLATE utf8mb4_unicode_ci NOT NULL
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
  MODIFY `Id` int NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT для таблицы `QrTokens`
--
ALTER TABLE `QrTokens`
  MODIFY `Id` int NOT NULL AUTO_INCREMENT;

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
