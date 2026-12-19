import AppKit
import Security

// This executable never exports passwords. Only the pinned JDK receives stdin.
func fail(_ message: String) -> Never {
    FileHandle.standardError.write(Data((message + "\n").utf8))
    exit(1)
}
let home = FileManager.default.homeDirectoryForCurrentUser
let jdk = home.appendingPathComponent("Applications/Unity/Hub/Editor/6000.3.28f1/PlaybackEngines/AndroidPlayer/OpenJDK/bin")
let store = home.appendingPathComponent("Documents/SigningKeys/GhostBubble/ghostbubble-upload.jks")
let builds = home.appendingPathComponent("Documents/Projects/ghostbubblehalloween/Builds").resolvingSymlinksInPath()
let alias = "ghostbubble"
let item: [String:Any] = [
    kSecClass as String: kSecClassGenericPassword,
    kSecAttrService as String: "com.midflow.ghostbubble.upload",
    kSecAttrAccount as String: alias,
    kSecAttrSynchronizable as String: false
]
func java(_ tool: String, _ args: [String], _ secret: Data) -> Bool {
    guard !secret.isEmpty, secret.count <= 1024, !secret.contains(10), !secret.contains(13),
          !secret.contains(0) else { return false }
    let process = Process(), pipe = Pipe()
    process.executableURL = jdk.appendingPathComponent(tool)
    process.currentDirectoryURL = home
    process.environment = ["HOME":home.path, "PATH":"/usr/bin:/bin", "LC_ALL":"en_US.UTF-8"]
    process.arguments = ["-keystore",store.path,"-storetype","JKS"] + args
    process.standardInput = pipe
    process.standardOutput = FileHandle.nullDevice
    process.standardError = FileHandle.nullDevice
    do {
        try process.run()
        try pipe.fileHandleForWriting.write(contentsOf: secret + Data([10]))
        try pipe.fileHandleForWriting.close()
        process.waitUntilExit()
        return process.terminationStatus == 0
    } catch { return false }
}
let args = CommandLine.arguments
if args.count == 2 && args[1] == "setup" {
    guard SecItemCopyMatching(item as CFDictionary,nil) == errSecItemNotFound else {
        fail("Keychain unavailable or item already exists. No changes.")
    }
    let app = NSApplication.shared
    app.setActivationPolicy(.regular)
    let alert = NSAlert()
    alert.messageText = "Ghost Bubble Adventure • macOS Keychain"
    alert.informativeText = "Nhập mật khẩu Upload Key hiện tại. Chỉ lưu trên Mac sau khi kiểm tra đúng. Không tạo khóa mới hoặc tải bản build lên."
    let field = NSSecureTextField(frame: NSRect(x:0,y:0,width:340,height:28))
    field.placeholderString = "Mật khẩu keystore"
    alert.accessoryView = field
    alert.addButton(withTitle:"Lưu vào Keychain")
    alert.addButton(withTitle:"Hủy")
    alert.window.initialFirstResponder = field
    app.activate(ignoringOtherApps:true)
    guard alert.runModal() == .alertFirstButtonReturn else { exit(2) }
    let password = Data(field.stringValue.utf8)
    field.stringValue = ""
    guard java("keytool",["-list","-alias",alias],password) else {
        fail("Keystore validation failed. No password stored.")
    }
    var add = item
    add[kSecValueData as String] = password
    add[kSecAttrLabel as String] = "Ghost Bubble Adventure • Upload Key"
    let status = SecItemAdd(add as CFDictionary,nil)
    guard status == errSecSuccess else { fail("Keychain save failed: \(status)") }
    print("Keychain enrollment completed.")
} else if args.count == 4 && args[1] == "sign" {
    let source = URL(fileURLWithPath:args[2]).standardizedFileURL.resolvingSymlinksInPath()
    let target = URL(fileURLWithPath:args[3]).standardizedFileURL.resolvingSymlinksInPath()
    let suffix = "/upload/launcher/build/outputs/bundle/release/launcher-release.aab"
    guard source.path.hasPrefix(builds.path+"/"), source.path.hasSuffix(suffix),
          target.lastPathComponent == "signed.aab",
          target.deletingLastPathComponent().lastPathComponent.hasPrefix("sign."),
          target.deletingLastPathComponent().deletingLastPathComponent().path == String(source.path.dropLast(suffix.count))+"/upload",
          !FileManager.default.fileExists(atPath:target.path) else { fail("Unexpected signing paths") }
    var query = item
    query[kSecReturnData as String] = true
    var result: CFTypeRef?
    let status = SecItemCopyMatching(query as CFDictionary,&result)
    guard status == errSecSuccess, let password = result as? Data else { fail("Keychain read failed: \(status)") }
    guard java("jarsigner",["-sigalg","SHA256withRSA","-digestalg","SHA-256","-signedjar",target.path,source.path,alias],password)
        else { fail("Local signing failed. Check keystore and alias passwords.") }
} else { fail("Expected setup or sign") }
