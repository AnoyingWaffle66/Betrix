CREATE DATABASE IF NOT EXISTS betrix;
USE betrix;

DROP TABLE IF EXISTS `user`;
CREATE TABLE `user` (
  `userId` VARCHAR(36) NOT NULL UNIQUE PRIMARY KEY,
  `firstName` VARCHAR(20) NOT NULL,
  `lastName` VARCHAR(20) NOT NULL,
  `email` VARCHAR(50) NOT NULL UNIQUE,
  `username` VARCHAR(25) NOT NULL UNIQUE,
  `password` CHAR(128) NOT NULL,
  `role` VARCHAR(5) NOT NULL DEFAULT 'user',
  `isActive` TINYINT(1) NOT NULL DEFAULT 1
);

INSERT INTO `user` (userId, firstName, lastname, email, username, password, role) VALUES ('ae5e4e82-6025-4d1a-9e04-7e574b92168a', 'SysAdmin', 'SysAdmin', 'betrixbet@betrix.com', 'Admin', '015eea55d7e33e18684dfa9b8f7270a6a6f2336df3c5554e4a1aaa98bbfc172a6ff0b2732264ef5832b983560eed8de3910609185cd05c85b99a4a7dcaa987b5', 'admin' );
