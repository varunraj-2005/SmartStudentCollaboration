const fs = require('fs');
const path = require('path');

function walkDir(dir, callback) {
    fs.readdirSync(dir).forEach(f => {
        let dirPath = path.join(dir, f);
        let isDirectory = fs.statSync(dirPath).isDirectory();
        isDirectory ? walkDir(dirPath, callback) : callback(dirPath);
    });
}

walkDir('c:/Users/vijay/Downloads/Projrect/SmartStudentCollaboration/Frontend/src', function(filePath) {
    if (!filePath.endsWith('.tsx')) return;
    if (filePath.replace(/\\/g, '/').includes('components/ui/button.tsx')) return;
    
    let content = fs.readFileSync(filePath, 'utf8');
    if (content.includes('<button') || content.includes('</button>')) {
        // Add import
        if (!content.includes('import { Button }')) {
            const lastImportIndex = content.lastIndexOf('import ');
            if (lastImportIndex !== -1) {
                const endOfLine = content.indexOf('\n', lastImportIndex);
                content = content.slice(0, endOfLine + 1) + 'import { Button } from "@/components/ui/button";\n' + content.slice(endOfLine + 1);
            } else {
                content = 'import { Button } from "@/components/ui/button";\n' + content;
            }
        }
        
        // Replace tags
        content = content.replace(/<button([^>a-zA-Z])/g, '<Button');
        content = content.replace(/<\/button>/g, '</Button>');
        
        fs.writeFileSync(filePath, content, 'utf8');
        console.log('Fixed ' + filePath);
    }
});
