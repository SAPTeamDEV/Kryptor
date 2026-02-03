# Contributing to this project

This project has adopted the code of conduct defined by the Contributor Covenant to clarify expected behavior in our community.
For more information see the [.NET Foundation Code of Conduct](https://dotnetfoundation.org/code-of-conduct).

## Prerequisites

1. Linux or windows operating system (MacOS is not tested but may work)
2. .NET SDK 10.0 or later
3. Git (Required for cloning the repository and gitversioning)
4. Working c compiler for AOT builds
5. A code editor such as Visual Studio, Visual Studio Code (optional)

## Getting Started

1. Fork the repository on GitHub
2. Clone your forked repository to your local machine
   ```bash
   git clone <your-forked-repo-url>
   ```
3. Navigate to the project directory
   ```bash
   cd Kryptor
   ```
4. Build the project using the provided build script
   ```bash
   ./build.sh -t build-all -c Debug
   ```
5. Run tests to ensure everything is working correctly
   ```bash
   ./build.sh -t test-all
   ```
6. Start coding! Make your changes and improvements.

For windows, use `build.ps1` instead of `build.sh`.

To see all avaiable build targets, run:
```bash
./build.sh --tree
```
or
```bash
./build.sh --description
```
to get detailed information about each target.