import AVFoundation
import AppKit
let asset=AVURLAsset(url:URL(fileURLWithPath:CommandLine.arguments[1]))
let root=URL(fileURLWithPath:CommandLine.arguments[2])
let gen=AVAssetImageGenerator(asset:asset)
gen.requestedTimeToleranceBefore = .zero
gen.requestedTimeToleranceAfter = .zero
for i in 0...98 {
    let t=Double(i)/10.0
    let cg=try gen.copyCGImage(at:CMTime(seconds:t,preferredTimescale:600),actualTime:nil)
    let bottom=cg.cropping(to:CGRect(x:0,y:980,width:720,height:190))!
    let im=NSBitmapImageRep(cgImage:bottom)
    try im.representation(using:.png,properties:[:])!.write(to:root.appendingPathComponent("v\(i).png"))
}
