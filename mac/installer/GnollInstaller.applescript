-- Gnoll for macOS -- installer app
-- Compiled with osacompile by the `release` target; resources
-- (install.sh + payload) live in Contents/Resources.

set defaultDir to (POSIX path of (path to home folder)) & "Library/Application Support/Steam/steamapps/common/Gnomoria"

try
	set defaultLocation to POSIX file defaultDir as alias
on error
	set defaultLocation to path to home folder
end try

try
	set gnomoriaApp to choose file with prompt "Select your Gnomoria.app" of type {"app"} default location defaultLocation
on error
	return -- user cancelled
end try

set resDir to (POSIX path of (path to me)) & "Contents/Resources/"
set cmd to "/bin/bash " & quoted form of (resDir & "install.sh") & " " & quoted form of (POSIX path of gnomoriaApp)

try
	do shell script cmd
	display dialog "Gnoll installed successfully!

Launch Gnomoria as usual and look for the 'Gnoll Mod Loader' button on the main menu. Enable mods there, then restart the game." buttons {"OK"} default button "OK" with title "Gnoll Installer"
on error errMsg
	display dialog "Install failed:

" & errMsg buttons {"OK"} default button "OK" with icon stop with title "Gnoll Installer"
end try
